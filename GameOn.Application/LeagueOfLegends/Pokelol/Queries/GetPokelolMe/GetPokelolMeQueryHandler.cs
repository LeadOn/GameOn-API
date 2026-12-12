// <copyright file="GetPokelolMeQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolMe
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetPokelolMeQueryHandler class.
    /// </summary>
    public class GetPokelolMeQueryHandler : IRequestHandler<GetPokelolMeQuery, PokelolMeDto>
    {
        private readonly IApplicationDbContext context;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolMeQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="mediator">Mediator.</param>
        public GetPokelolMeQueryHandler(IApplicationDbContext context, ISender mediator)
        {
            this.context = context;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<PokelolMeDto> Handle(GetPokelolMeQuery request, CancellationToken cancellationToken)
        {
            var player = await PokelolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            var now = DateTime.UtcNow;
            var runs = await this.context.PokelolRuns
                .AsNoTracking()
                .Where(x => x.PlayerId == player.Id)
                .OrderByDescending(x => x.Number)
                .ToListAsync(cancellationToken);
            var profile = await this.context.PokelolProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.PlayerId == player.Id, cancellationToken);
            var owned = PokelolJson.ReadOrDefault<Dictionary<string, List<int>>>(profile?.OwnedSkins);

            // A player who is not an admin plays the default rules, so that is what they are shown.
            var rules = request.IsAdmin ? PokelolJson.ReadOrDefault<PokelolRules>(profile?.DefaultRules) : null;

            // One run played per queue, the latest first.
            var current = runs.Where(x => x.Status is "starter" or "active" or "paused").GroupBy(x => x.Mode).Select(g => g.First()).ToList();

            return new PokelolMeDto
            {
                PlayerId = player.Id,
                RiotId = PokelolRunViews.PlayerRef(player).RiotId,
                HasRiotAccount = !string.IsNullOrEmpty(player.RiotGamesPUUID),
                ActiveRunId = current.FirstOrDefault()?.Id,
                ActiveRunIds = current.Select(x => x.Id).ToList(),
                Runs = runs.Select(x =>
                {
                    var state = PokelolJson.ReadRun(x.State);
                    state.Id = x.Id;
                    return PokelolRunViews.Card(state, player, now);
                }).ToList(),
                DefaultRules = rules is null ? PokelolRuleBook.DefaultRules() : PokelolRuleBook.Sanitize(PokelolRuleBook.FillNewRules(rules), "solo"),
                OwnedSkins = owned?.Values.Sum(x => x.Count),
                OwnedSkinsUpdatedOn = profile?.OwnedSkinsUpdatedOn,
            };
        }
    }
}
