// <copyright file="GetPokelolLeaderboardQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolLeaderboard
{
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

            var cards = runs.Select(x =>
            {
                var state = PokelolJson.ReadRun(x.State);
                state.Id = x.Id;
                return PokelolRunViews.Card(state, x.Player, now);
            }).ToList();

            return cards
                .GroupBy(c => c.Player.Id)
                .Select(g =>
                {
                    // The score first (survival weighed by queue and elo), then survival, the elo held along the way and
                    // the wins: the order runs are compared in.
                    var ordered = g
                        .OrderByDescending(c => c.Summary.Score)
                        .ThenByDescending(c => c.Summary.Survived)
                        .ThenByDescending(c => c.Summary.AvgAbs ?? -1)
                        .ThenByDescending(c => c.Summary.Wins)
                        .ToList();
                    var best = ordered[0];
                    var current = g.FirstOrDefault(c => c.Status is "active" or "paused");
                    return new PokelolLeaderboardEntryDto
                    {
                        Player = best.Player,
                        BestRun = best,
                        CurrentRun = current is not null && current.Id != best.Id ? current : null,
                        Runs = g.Count(),
                    };
                })
                .OrderByDescending(e => e.BestRun.Summary.Score)
                .ThenByDescending(e => e.BestRun.Summary.Survived)
                .ThenByDescending(e => e.BestRun.Summary.AvgAbs ?? -1)
                .ThenByDescending(e => e.BestRun.Summary.Wins)
                .Select((e, i) =>
                {
                    e.Position = i + 1;
                    return e;
                })
                .ToList();
        }
    }
}
