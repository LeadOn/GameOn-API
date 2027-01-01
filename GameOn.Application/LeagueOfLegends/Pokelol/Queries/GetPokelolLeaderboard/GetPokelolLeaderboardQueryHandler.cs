// <copyright file="GetPokelolLeaderboardQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolLeaderboard
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetPokelolLeaderboardQueryHandler class.
    /// </summary>
    public class GetPokelolLeaderboardQueryHandler : IRequestHandler<GetPokelolLeaderboardQuery, List<PokelolLeaderboardEntryDto>>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolLeaderboardQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        public GetPokelolLeaderboardQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <summary>
        /// Ranks the players by their best run. The rules changed how long a run lasts: one played under earlier rules never
        /// stands before a current one, and has no place.
        /// </summary>
        /// <param name="cards">The runs of the crew.</param>
        /// <returns>The players, in order.</returns>
        public static List<PokelolLeaderboardEntryDto> Rank(IEnumerable<PokelolRunCardDto> cards)
        {
            var place = 0;
            return Best(cards)
                .GroupBy(c => c.Player.Id)
                .Select(g =>
                {
                    // Already in order: the first is the best.
                    var best = g.First();
                    return new PokelolLeaderboardEntryDto
                    {
                        Position = best.Outdated ? null : ++place,
                        Player = best.Player,
                        BestRun = best,
                        CurrentRuns = g.Where(c => c.Status is "active" or "paused").ToList(),
                        Runs = g.Count(),
                    };
                })
                .ToList();
        }

        /// <inheritdoc/>
        public async Task<List<PokelolLeaderboardEntryDto>> Handle(GetPokelolLeaderboardQuery request, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            // A run still on its starter has not survived anything yet: it does not rank.
            var runs = await this.context.PokelolRuns
                .AsNoTracking()
                .Include(x => x.Player)
                .Where(x => x.Status != "starter")
                .ToListAsync(cancellationToken);

            return Rank(runs.Select(x =>
            {
                var state = PokelolJson.ReadRun(x.State);
                state.Id = x.Id;
                var card = PokelolRunViews.Card(state, x.Player, now);
                card.Graves = PokelolEngine.IsLive(state) ? PokelolRunViews.Graves(state) : null;
                return card;
            }));
        }

        // The order runs are compared in: the current rules first, the score (survival weighed by queue and elo), then
        // survival, the elo held along the way and the wins.
        private static IEnumerable<PokelolRunCardDto> Best(IEnumerable<PokelolRunCardDto> cards) => cards
            .OrderBy(c => c.Outdated)
            .ThenByDescending(c => c.Summary.Score)
            .ThenByDescending(c => c.Summary.Survived)
            .ThenByDescending(c => c.Summary.AvgAbs ?? -1)
            .ThenByDescending(c => c.Summary.Wins);
    }
}
