// <copyright file="RefreshLoLApexCutoffsJob.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Services.Jobs
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.Application.LeagueOfLegends.Ranked.Commands.RefreshApexCutoffs;
    using MediatR;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Reads, every six hours, what Grandmaster and Challenger take in both ranked queues (four league-v4 calls).
    /// One row a day and a queue: a later pass the same day replaces the day's row.
    /// </summary>
    /// <param name="serviceScopeFactory">Factory creating a dependency injection scope for each run.</param>
    /// <param name="logger">Logger.</param>
    public class RefreshLoLApexCutoffsJob(IServiceScopeFactory serviceScopeFactory, ILogger<RefreshLoLApexCutoffsJob> logger) : BackgroundService
    {
        private readonly PeriodicTimer timer = new(TimeSpan.FromHours(6));

        /// <inheritdoc/>
        public override void Dispose()
        {
            this.timer.Dispose();
            base.Dispose();
        }

        /// <inheritdoc/>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("RefreshLoLApexCutoffsJob started.");
            await Task.Delay(TimeSpan.FromMinutes(3), stoppingToken);

            do
            {
                try
                {
                    using var scope = serviceScopeFactory.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<ISender>();
                    var written = await mediator.Send(new RefreshApexCutoffsCommand(), stoppingToken);
                    logger.LogInformation("RefreshLoLApexCutoffsJob wrote {Written} tiers.", written);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "RefreshLoLApexCutoffsJob tick failed, retrying on the next one.");
                }
            }
            while (await this.timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
