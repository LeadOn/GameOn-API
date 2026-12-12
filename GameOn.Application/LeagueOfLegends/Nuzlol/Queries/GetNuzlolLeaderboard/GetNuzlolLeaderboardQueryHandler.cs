// <copyright file="GetNuzlolLeaderboardQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolLeaderboard
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetNuzlolLeaderboardQueryHandler class.
    /// </summary>
    public class GetNuzlolLeaderboardQueryHandler : IRequestHandler<GetNuzlolLeaderboardQuery, List<NuzlolLeaderboardEntryDto>>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetNuzlolLeaderboardQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        public GetNuzlolLeaderboardQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc/>
        public async Task<List<NuzlolLeaderboardEntryDto>> Handle(GetNuzlolLeaderboardQuery request, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            // A run still on its starter has not survived anything yet: it does not rank.
            var runs = await this.context.NuzlolRuns
                .AsNoTracking()
                .Include(x => x.Player)
                .Where(x => x.Status != "starter")
                .ToListAsync(cancellationToken);

            var cards = runs.Select(x =>
            {
                var state = NuzlolJson.ReadRun(x.State);
                state.Id = x.Id;
                return NuzlolRunViews.Card(state, x.Player, now);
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
                    return new NuzlolLeaderboardEntryDto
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
