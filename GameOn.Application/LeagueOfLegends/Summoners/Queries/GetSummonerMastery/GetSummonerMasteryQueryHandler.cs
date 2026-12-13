// <copyright file="GetSummonerMasteryQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Queries.GetSummonerMastery
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetSummonerMasteryQueryHandler class.
    /// </summary>
    public class GetSummonerMasteryQueryHandler : IRequestHandler<GetSummonerMasteryQuery, LoLMasteryDto?>
    {
        private const int MaxLimit = 200;

        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetSummonerMasteryQueryHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public GetSummonerMasteryQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc />
        public async Task<LoLMasteryDto?> Handle(GetSummonerMasteryQuery request, CancellationToken cancellationToken)
        {
            var rows = await this.context.LeagueOfLegendsChampionMasteries
                .AsNoTracking()
                .Where(x => x.PlayerId == request.PlayerId)
                .OrderByDescending(x => x.Points)
                .ThenBy(x => x.ChampionId)
                .ToListAsync(cancellationToken);

            // Nothing read yet (the job has not reached the account, or Riot has nothing): no content.
            if (rows.Count == 0)
            {
                return null;
            }

            return new LoLMasteryDto
            {
                ReadOn = rows.Max(x => x.ReadOn),
                ChampionCount = rows.Count(x => x.Points > 0),
                TotalPoints = rows.Sum(x => (long)x.Points),
                TotalLevel = rows.Sum(x => x.Level),
                Champions = rows
                    .Take(Math.Clamp(request.Limit, 1, MaxLimit))
                    .Select(x => new LoLChampionMasteryDto
                    {
                        ChampionId = x.ChampionId,
                        Level = x.Level,
                        Points = x.Points,
                        LastPlayedOn = x.LastPlayedOn,
                        SeasonMilestone = x.SeasonMilestone,
                        MarksRequired = x.MarksRequired,
                        MarksEarned = x.MarksEarned,
                    })
                    .ToList(),
            };
        }
    }
}
