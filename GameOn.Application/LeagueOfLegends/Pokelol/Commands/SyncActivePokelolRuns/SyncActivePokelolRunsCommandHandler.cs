// <copyright file="SyncActivePokelolRunsCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.SyncActivePokelolRuns
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// SyncActivePokelolRunsCommandHandler class.
    /// </summary>
    public class SyncActivePokelolRunsCommandHandler : IRequestHandler<SyncActivePokelolRunsCommand, int>
    {
        private readonly IApplicationDbContext context;
        private readonly IPokelolRunService runs;
        private readonly ILogger<SyncActivePokelolRunsCommandHandler> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SyncActivePokelolRunsCommandHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="runs">Run service.</param>
        /// <param name="logger">Logger.</param>
        public SyncActivePokelolRunsCommandHandler(IApplicationDbContext context, IPokelolRunService runs, ILogger<SyncActivePokelolRunsCommandHandler> logger)
        {
            this.context = context;
            this.runs = runs;
            this.logger = logger;
        }

        /// <inheritdoc/>
        public async Task<int> Handle(SyncActivePokelolRunsCommand request, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var active = await this.context.PokelolRuns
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
                    this.logger.LogError(ex, "PokeLoL: syncing run {RunId} failed.", run.Id);
                }
            }

            return synced;
        }
    }
}
