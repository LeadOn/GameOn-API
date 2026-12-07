// <copyright file="SyncPokelolRunsJob.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Services.Jobs
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Commands.SyncActivePokelolRuns;
    using MediatR;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Applies the games of every PokeLoL run being played, so that a run moves on even when nobody has its
    /// page open. The page itself asks for a sync as soon as the local bridge sees a game end.
    /// </summary>
    // False positive: StyleCop 1.1.118 predates C# 12 primary constructors (see RefreshLeagueSummonerRanksJob).
#pragma warning disable SA1009 // Closing parenthesis should not be followed by a space.
    public class SyncPokelolRunsJob(IServiceScopeFactory serviceScopeFactory, ILogger<SyncPokelolRunsJob> logger) : BackgroundService
#pragma warning restore SA1009 // Closing parenthesis should not be followed by a space.
    {
        private readonly PeriodicTimer timer = new (TimeSpan.FromMinutes(3));

        /// <inheritdoc/>
        public override void Dispose()
        {
            this.timer.Dispose();
            base.Dispose();
        }

        /// <inheritdoc/>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("SyncPokelolRunsJob started.");

            while (await this.timer.WaitForNextTickAsync(stoppingToken))
            {
                // An exception escaping ExecuteAsync stops the whole host: the tick is logged and skipped.
                try
                {
                    using var scope = serviceScopeFactory.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Send(new SyncActivePokelolRunsCommand(), stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "SyncPokelolRunsJob tick failed, retrying on the next one.");
                }
            }
        }
    }
}
