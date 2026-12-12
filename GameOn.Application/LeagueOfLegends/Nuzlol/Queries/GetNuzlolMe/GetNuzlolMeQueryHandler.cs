// <copyright file="GetNuzlolMeQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolMe
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetNuzlolMeQueryHandler class.
    /// </summary>
    public class GetNuzlolMeQueryHandler : IRequestHandler<GetNuzlolMeQuery, NuzlolMeDto>
    {
        private readonly IApplicationDbContext context;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetNuzlolMeQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="mediator">Mediator.</param>
        public GetNuzlolMeQueryHandler(IApplicationDbContext context, ISender mediator)
        {
            this.context = context;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<NuzlolMeDto> Handle(GetNuzlolMeQuery request, CancellationToken cancellationToken)
        {
            var player = await NuzlolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            var now = DateTime.UtcNow;
            var runs = await this.context.NuzlolRuns
                .AsNoTracking()
                .Where(x => x.PlayerId == player.Id)
                .OrderByDescending(x => x.Number)
                .ToListAsync(cancellationToken);
            var profile = await this.context.NuzlolProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.PlayerId == player.Id, cancellationToken);
            var owned = NuzlolJson.ReadOrDefault<Dictionary<string, List<int>>>(profile?.OwnedSkins);

            // A player who is not an admin plays the default rules, so that is what they are shown.
            var rules = request.IsAdmin ? NuzlolJson.ReadOrDefault<NuzlolRules>(profile?.DefaultRules) : null;

            // One run played per queue, the latest first.
            var current = runs.Where(x => x.Status is "starter" or "active" or "paused").GroupBy(x => x.Mode).Select(g => g.First()).ToList();

            return new NuzlolMeDto
            {
                PlayerId = player.Id,
                RiotId = NuzlolRunViews.PlayerRef(player).RiotId,
                HasRiotAccount = !string.IsNullOrEmpty(player.RiotGamesPUUID),
                ActiveRunId = current.FirstOrDefault()?.Id,
                ActiveRunIds = current.Select(x => x.Id).ToList(),
                Runs = runs.Select(x =>
                {
                    var state = NuzlolJson.ReadRun(x.State);
                    state.Id = x.Id;
                    return NuzlolRunViews.Card(state, player, now);
                }).ToList(),
                DefaultRules = rules is null ? NuzlolRuleBook.DefaultRules() : NuzlolRuleBook.Sanitize(NuzlolRuleBook.FillNewRules(rules), "solo"),
                OwnedSkins = owned?.Values.Sum(x => x.Count),
                OwnedSkinsUpdatedOn = profile?.OwnedSkinsUpdatedOn,
            };
        }
    }
}
