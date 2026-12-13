// <copyright file="RefreshLeagueQueuesJob.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Services.Jobs
{
    using GameOn.Application.LeagueOfLegends.Queues.Commands.SyncQueues;
    using MediatR;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Background service that refreshes League of Legends queue types once a day.
    /// </summary>
    /// <param name="serviceScopeFactory">Factory creating a dependency injection scope for each run.</param>
    /// <param name="logger">Logger.</param>
    public class RefreshLeagueQueuesJob(IServiceScopeFactory serviceScopeFactory, ILogger<RefreshLeagueQueuesJob> logger) : BackgroundService
    {
        private readonly PeriodicTimer timer = new(TimeSpan.FromHours(24));

        /// <inheritdoc/>
        public override void Dispose()
        {
            this.timer.Dispose();
            base.Dispose();
        }

        /// <inheritdoc/>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("RefreshLeagueQueuesJob started.");

            while (await this.timer.WaitForNextTickAsync(stoppingToken))
            {
                logger.LogInformation("RefreshLeagueQueuesJob tick at {Time} — refreshing queue types.", DateTimeOffset.UtcNow);

                // An exception escaping ExecuteAsync ends this job for good, so a third party hiccup on one tick
                // would stop it until the next restart. The tick is logged and skipped, and the next one tries again.
                // The filter tests the token, not the exception type: an HttpClient timeout is an
                // OperationCanceledException too, and only a shutdown must get through.
                try
                {
                    using var scope = serviceScopeFactory.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Send(new SyncQueuesCommand(), stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "RefreshLeagueQueuesJob tick failed, retrying on the next one.");
                }
            }
        }
    }
}
