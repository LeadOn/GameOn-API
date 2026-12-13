// <copyright file="RefreshLeaguePlayerExtrasCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Commands.RefreshLeaguePlayerExtras
{
    using GameOn.Application.Common.Services;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using GameOn.External.RiotGames.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// RefreshLeaguePlayerExtrasCommandHandler class.
    /// </summary>
    public class RefreshLeaguePlayerExtrasCommandHandler : IRequestHandler<RefreshLeaguePlayerExtrasCommand, bool>
    {
        private readonly IApplicationDbContext context;
        private readonly IChampionMasteryService masteryService;
        private readonly IChallengesService challengesService;

        /// <summary>
        /// Initializes a new instance of the <see cref="RefreshLeaguePlayerExtrasCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="masteryService">champion-mastery-v4, injected.</param>
        /// <param name="challengesService">challenges-v1, injected.</param>
        public RefreshLeaguePlayerExtrasCommandHandler(IApplicationDbContext context, IChampionMasteryService masteryService, IChallengesService challengesService)
        {
            this.context = context;
            this.masteryService = masteryService;
            this.challengesService = challengesService;
        }

        /// <inheritdoc />
        public async Task<bool> Handle(RefreshLeaguePlayerExtrasCommand request, CancellationToken cancellationToken)
        {
            var player = await this.context.Players.FirstOrDefaultAsync(x => x.Id == request.PlayerId, cancellationToken);
            if (player is null || string.IsNullOrEmpty(player.RiotGamesPUUID))
            {
                return false;
            }

            // Both calls first: nothing is written when one of them fails.
            var masteries = await this.masteryService.GetChampionMasteries(player.RiotGamesPUUID, cancellationToken);
            var challenges = await this.challengesService.GetPlayerData(player.RiotGamesPUUID, cancellationToken);
            var now = DateTime.UtcNow;

            var stored = await this.context.LeagueOfLegendsChampionMasteries
                .Where(x => x.PlayerId == player.Id)
                .ToDictionaryAsync(x => x.ChampionId, cancellationToken);
            var seen = new HashSet<int>();
            foreach (var mastery in masteries.Where(x => x.ChampionId > 0))
            {
                if (!seen.Add(mastery.ChampionId))
                {
                    continue;
                }

                if (!stored.TryGetValue(mastery.ChampionId, out var row))
                {
                    row = new LoLChampionMastery { PlayerId = player.Id, ChampionId = mastery.ChampionId };
                    this.context.LeagueOfLegendsChampionMasteries.Add(row);
                }

                row.Level = mastery.ChampionLevel;
                row.Points = mastery.ChampionPoints;
                row.LastPlayedOn = mastery.LastPlayTime > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(mastery.LastPlayTime).UtcDateTime : null;
                row.SeasonMilestone = mastery.ChampionSeasonMilestone;
                row.MarksRequired = mastery.MarkRequiredForNextLevel;
                row.MarksEarned = mastery.TokensEarned;
                row.ReadOn = now;
            }

            foreach (var gone in stored.Values.Where(x => !seen.Contains(x.ChampionId)))
            {
                this.context.LeagueOfLegendsChampionMasteries.Remove(gone);
            }

            if (challenges?.TotalPoints is { } points)
            {
                player.LolChallengePoints = points.Current;
                player.LolChallengeLevel = LoLRankOrder.Tier(points.Level);
                player.LolChallengePercentile = points.Percentile is >= 0 and <= 1 ? points.Percentile : null;
            }

            if (challenges is not null)
            {
                var titleId = challenges.Preferences?.Title?.Trim();
                titleId = string.IsNullOrEmpty(titleId) || titleId.Length > Player.LolTitleIdMaxLength ? null : titleId;
                if (titleId is null)
                {
                    player.LolTitle = null;
                }
                else if (request.TitleNames.TryGetValue(titleId, out var name))
                {
                    player.LolTitle = TextBounds.Clip(name, Player.LolTitleMaxLength);
                }
                else if (titleId != player.LolTitleId)
                {
                    // A new title without a name (unknown to Community Dragon, or the file unread): no name rather than the old one.
                    player.LolTitle = null;
                }

                player.LolTitleId = titleId;
            }

            player.LolExtrasRefreshedOn = now;
            await this.context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
