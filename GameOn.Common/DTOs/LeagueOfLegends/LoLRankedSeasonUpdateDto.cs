// <copyright file="LoLRankedSeasonUpdateDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLRankedSeasonUpdateDto class. An admin's correction of an account's rank over one season.
    /// A side left empty (no tier) is cleared.
    /// </summary>
    public class LoLRankedSeasonUpdateDto
    {
        /// <summary>
        /// Gets or sets the account.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the queue (RANKED_SOLO_5x5 or RANKED_FLEX_SR).
        /// </summary>
        public string QueueType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets Riot's season ID.
        /// </summary>
        public int SeasonId { get; set; }

        /// <summary>
        /// Gets or sets the tier at the end of the season.
        /// </summary>
        public string? EndTier { get; set; }

        /// <summary>
        /// Gets or sets the division at the end of the season.
        /// </summary>
        public string? EndDivision { get; set; }

        /// <summary>
        /// Gets or sets the LP at the end of the season.
        /// </summary>
        public int? EndLp { get; set; }

        /// <summary>
        /// Gets or sets the highest tier.
        /// </summary>
        public string? HighestTier { get; set; }

        /// <summary>
        /// Gets or sets the highest division.
        /// </summary>
        public string? HighestDivision { get; set; }

        /// <summary>
        /// Gets or sets the LP of the highest rank.
        /// </summary>
        public int? HighestLp { get; set; }
    }
}
