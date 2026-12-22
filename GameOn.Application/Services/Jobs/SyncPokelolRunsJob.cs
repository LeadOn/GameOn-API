// <copyright file="SyncPokelolRunsJob.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Services.Jobs
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Commands.SyncActivePokelolRuns;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using MediatR;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Applies the games of every PokeLoL run being played, so that a run moves on even when nobody has its
    /// page open. The page itself asks for a sync as soon as the local bridge sees a game end.
    /// </summary>
    /// <param name="serviceScopeFactory">Factory creating a dependency injection scope for each run.</param>
    /// <param name="logger">Logger.</param>
    public class SyncPokelolRunsJob(IServiceScopeFactory serviceScopeFactory, ILogger<SyncPokelolRunsJob> logger) : BackgroundService
    {
        private readonly PeriodicTimer timer = new(TimeSpan.FromMinutes(3));

        /// <inheritdoc/>
        public override void Dispose()
        {
            this.timer.Dispose();
            base.Dispose();
        }

        /// <inheritdoc/>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Said once at start: a date mistyped in the setting closes PokeLoL without any other sign.
            var openSince = PokelolOpening.OpenSince();
            logger.LogInformation("SyncPokelolRunsJob started, PokeLoL {State}.", openSince is null ? $"closed ({PokelolOpening.Variable} holds no date)" : $"open since {openSince:u}");

            while (await this.timer.WaitForNextTickAsync(stoppingToken))
            {
                // An exception escaping ExecuteAsync ends this job for good: the tick is logged and skipped. The
                // filter tests the token, not the exception type: an HttpClient timeout is an
                // OperationCanceledException too, and only a shutdown must get through.
                try
                {
                    using var scope = serviceScopeFactory.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Send(new SyncActivePokelolRunsCommand(), stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "SyncPokelolRunsJob tick failed, retrying on the next one.");
                }
            }
        }
    }
}
