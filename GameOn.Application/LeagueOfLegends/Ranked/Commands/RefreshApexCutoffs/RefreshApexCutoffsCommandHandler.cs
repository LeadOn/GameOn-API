// <copyright file="RefreshApexCutoffsCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Commands.RefreshApexCutoffs
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using GameOn.External.RiotGames.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// RefreshApexCutoffsCommandHandler class.
    /// </summary>
    public class RefreshApexCutoffsCommandHandler : IRequestHandler<RefreshApexCutoffsCommand, int>
    {
        private static readonly string[] ApexTiers = { "GRANDMASTER", "CHALLENGER" };

        private readonly IApplicationDbContext context;
        private readonly ILeagueService leagueService;

        /// <summary>
        /// Initializes a new instance of the <see cref="RefreshApexCutoffsCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="leagueService">league-v4, injected.</param>
        public RefreshApexCutoffsCommandHandler(IApplicationDbContext context, ILeagueService leagueService)
        {
            this.context = context;
            this.leagueService = leagueService;
        }

        /// <inheritdoc />
        public async Task<int> Handle(RefreshApexCutoffsCommand request, CancellationToken cancellationToken)
        {
            var day = DateTime.UtcNow.Date;
            var written = 0;

            foreach (var queueType in LoLRankOrder.RankedQueues)
            {
                foreach (var tier in ApexTiers)
                {
                    var league = await this.leagueService.GetApexLeague(queueType, tier, cancellationToken);

                    // An empty league (the first days of a season) says nothing of what it takes: kept as it was.
                    if (league is null || league.Entries.Count == 0)
                    {
                        continue;
                    }

                    var row = await this.context.LeagueOfLegendsApexCutoffs
                        .FirstOrDefaultAsync(x => x.Day == day && x.QueueType == queueType && x.Tier == tier, cancellationToken);
                    if (row is null)
                    {
                        row = new LoLApexCutoff { Day = day, QueueType = queueType, Tier = tier };
                        this.context.LeagueOfLegendsApexCutoffs.Add(row);
                    }

                    row.Places = league.Entries.Count;
                    row.MinLp = league.Entries.Min(x => x.LeaguePoints);
                    row.ReadOn = DateTime.UtcNow;
                    written++;
                }
            }

            await this.context.SaveChangesAsync(cancellationToken);
            return written;
        }
    }
}
