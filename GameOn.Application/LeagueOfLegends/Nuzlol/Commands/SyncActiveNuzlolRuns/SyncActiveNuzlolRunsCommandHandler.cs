// <copyright file="SyncActiveNuzlolRunsCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.SyncActiveNuzlolRuns
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// SyncActiveNuzlolRunsCommandHandler class.
    /// </summary>
    public class SyncActiveNuzlolRunsCommandHandler : IRequestHandler<SyncActiveNuzlolRunsCommand, int>
    {
        private readonly IApplicationDbContext context;
        private readonly INuzlolRunService runs;
        private readonly ILogger<SyncActiveNuzlolRunsCommandHandler> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SyncActiveNuzlolRunsCommandHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="runs">Run service.</param>
        /// <param name="logger">Logger.</param>
        public SyncActiveNuzlolRunsCommandHandler(IApplicationDbContext context, INuzlolRunService runs, ILogger<SyncActiveNuzlolRunsCommandHandler> logger)
        {
            this.context = context;
            this.runs = runs;
            this.logger = logger;
        }

        /// <inheritdoc/>
        public async Task<int> Handle(SyncActiveNuzlolRunsCommand request, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var active = await this.context.NuzlolRuns
                .AsNoTracking()
                .Where(x => x.Status == "active" || x.Status == "paused")
                .Select(x => new { x.Id, x.Player.LolRefreshedOn })
                .ToListAsync(cancellationToken);

            var synced = 0;
            foreach (var run in active)
            {
                var refresh = run.LolRefreshedOn is null || now - run.LolRefreshedOn > request.RefreshAfter;
                try
                {
                    await this.runs.Sync(run.Id, null, refresh, cancellationToken);
                    synced++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // One broken run must not keep the others from counting their games.
                    this.logger.LogError(ex, "NuzLoL: syncing run {RunId} failed.", run.Id);
                }
            }

            return synced;
        }
    }
}
