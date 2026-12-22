// <copyright file="SyncActiveNuzlolRunsCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.SyncActiveNuzlolRuns
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// SyncActiveNuzlolRunsCommandHandler class.
    /// </summary>
    public class SyncActiveNuzlolRunsCommandHandler : IRequestHandler<SyncActiveNuzlolRunsCommand, int>
    {
        // Well past the 20 minutes a game's LP are awaited.
        private static readonly TimeSpan LpSettleWindow = TimeSpan.FromHours(1);

        private readonly IApplicationDbContext context;
        private readonly IServiceScopeFactory scopes;
        private readonly ILogger<SyncActiveNuzlolRunsCommandHandler> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SyncActiveNuzlolRunsCommandHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="scopes">Scope factory: one scope, and one database context, per run.</param>
        /// <param name="logger">Logger.</param>
        public SyncActiveNuzlolRunsCommandHandler(IApplicationDbContext context, IServiceScopeFactory scopes, ILogger<SyncActiveNuzlolRunsCommandHandler> logger)
        {
            this.context = context;
            this.scopes = scopes;
            this.logger = logger;
        }

        /// <inheritdoc/>
        public async Task<int> Handle(SyncActiveNuzlolRunsCommand request, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            if (!NuzlolOpening.IsOpen(NuzlolOpening.OpenSince(), now))
            {
                return 0;
            }

            // A run that ended within the hour may still await the LP of its last game (NuzlolRunService.LpWait).
            var endedSince = now - LpSettleWindow;
            var active = await this.context.NuzlolRuns
                .AsNoTracking()
                .Where(x => x.Status == "active" || x.Status == "paused" || (x.EndedOn != null && x.EndedOn > endedSince))
                .Select(x => new { x.Id, x.Player.LolRefreshedOn })
                .ToListAsync(cancellationToken);

            var synced = 0;
            foreach (var run in active)
            {
                var refresh = run.LolRefreshedOn is null || now - run.LolRefreshedOn > request.RefreshAfter;

                // A context per run: a save that fails leaves its changes tracked, and a shared context would try them
                // again with every run after it.
                using var scope = this.scopes.CreateScope();
                try
                {
                    await scope.ServiceProvider.GetRequiredService<INuzlolRunService>().SyncInBackground(run.Id, refresh, cancellationToken);
                    synced++;
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    // One broken run must not keep the others from counting their games.
                    this.logger.LogError(ex, "NuzLoL: syncing run {RunId} failed.", run.Id);
                }
            }

            return synced;
        }
    }
}
