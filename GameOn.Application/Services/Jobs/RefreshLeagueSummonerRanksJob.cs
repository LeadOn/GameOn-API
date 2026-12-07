// <copyright file="RefreshLeagueSummonerRanksJob.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Services.Jobs
{
    using GameOn.Application.LeagueOfLegends.Summoners.Commands.UpdateAllPlayerRanks;
    using MediatR;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Background service that refreshes League of Legends summoner ranks every 20 minutes.
    /// </summary>
    /// <param name="serviceScopeFactory">Factory creating a dependency injection scope for each run.</param>
    /// <param name="logger">Logger.</param>
    public class RefreshLeagueSummonerRanksJob(IServiceScopeFactory serviceScopeFactory, ILogger<RefreshLeagueSummonerRanksJob> logger) : BackgroundService
    {
        private readonly PeriodicTimer timer = new(TimeSpan.FromMinutes(20));

        /// <inheritdoc/>
        public override void Dispose()
        {
            this.timer.Dispose();
            base.Dispose();
        }

        /// <inheritdoc/>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("RefreshLeagueSummonerRanksJob started.");

            while (await this.timer.WaitForNextTickAsync(stoppingToken))
            {
                logger.LogInformation("RefreshLeagueSummonerRanksJob tick at {Time} — refreshing summoner ranks.", DateTimeOffset.UtcNow);

                // An exception escaping ExecuteAsync stops the whole host (BackgroundServiceExceptionBehavior
                // defaults to StopHost), so a third party hiccup on one tick would take the API down with it.
                // The tick is logged and skipped, and the next one tries again.
                try
                {
                    using var scope = serviceScopeFactory.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Send(new UpdateAllPlayerRanksCommand(), stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "RefreshLeagueSummonerRanksJob tick failed, retrying on the next one.");
                }
            }
        }
    }
}
