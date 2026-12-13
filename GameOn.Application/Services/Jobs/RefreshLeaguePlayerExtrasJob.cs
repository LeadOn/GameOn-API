// <copyright file="RefreshLeaguePlayerExtrasJob.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Services.Jobs
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.Application.LeagueOfLegends.Summoners.Commands.RefreshLeaguePlayerExtras;
    using GameOn.Common.Interfaces;
    using GameOn.External.CommunityDragon.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Reads, every six hours, the champion mastery and challenges of every League account not archived (smurfs
    /// and accounts outside the crew included: a profile shows them all). Two Riot calls per account, one account
    /// at a time; mastery moves with every game, but nothing on a page needs it fresher.
    /// </summary>
    /// <param name="serviceScopeFactory">Factory creating a dependency injection scope for each account.</param>
    /// <param name="logger">Logger.</param>
    public class RefreshLeaguePlayerExtrasJob(IServiceScopeFactory serviceScopeFactory, ILogger<RefreshLeaguePlayerExtrasJob> logger) : BackgroundService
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
            logger.LogInformation("RefreshLeaguePlayerExtrasJob started.");

            // First pass shortly after start-up, behind the rank refresh, so that a deploy does not wait six hours.
            await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);

            do
            {
                try
                {
                    await this.RunOnce(stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "RefreshLeaguePlayerExtrasJob tick failed, retrying on the next one.");
                }
            }
            while (await this.timer.WaitForNextTickAsync(stoppingToken));
        }

        private async Task RunOnce(CancellationToken stoppingToken)
        {
            List<int> playerIds;
            IReadOnlyDictionary<string, string> titleNames = new Dictionary<string, string>();
            using (var scope = serviceScopeFactory.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
                playerIds = await context.Players
                    .Where(x => x.RiotGamesPUUID != null && !x.Archived)
                    .OrderBy(x => x.LolExtrasRefreshedOn)
                    .Select(x => x.Id)
                    .ToListAsync(stoppingToken);

                // The title names only dress the title: without them, the pass still reads everything else.
                try
                {
                    titleNames = await scope.ServiceProvider.GetRequiredService<ICommunityDragonChallengeService>().GetTitleNames(stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "RefreshLeaguePlayerExtrasJob could not read the title names.");
                }
            }

            var refreshed = 0;
            foreach (var playerId in playerIds)
            {
                // One scope per account: a failed save must not leave its changes in the next account's context.
                try
                {
                    using var scope = serviceScopeFactory.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<ISender>();
                    if (await mediator.Send(new RefreshLeaguePlayerExtrasCommand { PlayerId = playerId, TitleNames = titleNames }, stoppingToken))
                    {
                        refreshed++;
                    }
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "RefreshLeaguePlayerExtrasJob failed on player {PlayerId}.", playerId);
                }
            }

            logger.LogInformation("RefreshLeaguePlayerExtrasJob refreshed {Refreshed} of {Count} accounts.", refreshed, playerIds.Count);
        }
    }
}
