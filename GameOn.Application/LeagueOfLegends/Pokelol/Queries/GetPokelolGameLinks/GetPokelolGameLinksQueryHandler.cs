// <copyright file="GetPokelolGameLinksQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolGameLinks
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetPokelolGameLinksQueryHandler class.
    /// </summary>
    public class GetPokelolGameLinksQueryHandler : IRequestHandler<GetPokelolGameLinksQuery, List<PokelolGameLinkDto>>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolGameLinksQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        public GetPokelolGameLinksQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc/>
        public async Task<List<PokelolGameLinkDto>> Handle(GetPokelolGameLinksQuery request, CancellationToken cancellationToken)
        {
            var matchIds = PokelolGameLinks.Clean(request.MatchIds);
            if (matchIds.Count == 0)
            {
                return new List<PokelolGameLinkDto>();
            }

            // Only a tracked account (a player ID) can own a run: the stored participants say who played, and on which side.
            var participants = await this.context.LeagueOfLegendsGameParticipants
                .AsNoTracking()
                .Where(p => matchIds.Contains(p.MatchId) && p.PlayerId != null && (request.PlayerId == null || p.PlayerId == request.PlayerId))
                .Select(p => new { p.MatchId, PlayerId = p.PlayerId!.Value, p.TeamId })
                .ToListAsync(cancellationToken);
            var games = await this.context.LeagueOfLegendsGames
                .AsNoTracking()
                .Where(g => matchIds.Contains(g.MatchId))
                .Select(g => new { g.GameStart, g.GameEnd })
                .ToListAsync(cancellationToken);
            if (participants.Count == 0 || games.Count == 0)
            {
                return new List<PokelolGameLinkDto>();
            }

            // A run holds a game played while it was open: started before the game ended, not ended before it began.
            var playerIds = participants.Select(p => p.PlayerId).Distinct().ToList();
            var from = games.Min(g => g.GameStart).AddHours(-1);
            var to = games.Max(g => g.GameEnd).AddHours(1);
            var runs = await this.context.PokelolRuns
                .AsNoTracking()
                .Include(x => x.Player)
                .Where(x => playerIds.Contains(x.PlayerId) && x.StartedOn != null && x.StartedOn <= to && (x.EndedOn == null || x.EndedOn >= from))
                .ToListAsync(cancellationToken);

            var teams = participants
                .GroupBy(p => (p.MatchId, p.PlayerId))
                .ToDictionary(x => x.Key, x => x.First().TeamId);
            return PokelolGameLinks.Build(matchIds, runs.Select(x => (x, PokelolJson.ReadRun(x.State))), teams);
        }
    }
}
