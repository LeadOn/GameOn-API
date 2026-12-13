// <copyright file="LoLSeasonRankDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLSeasonRankDto class. One rank of a season, and where it comes from.
    /// </summary>
    public class LoLSeasonRankDto
    {
        /// <summary>
        /// Gets or sets the tier (IRON to CHALLENGER).
        /// </summary>
        public string Tier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the division, null from Master up.
        /// </summary>
        public string? Division { get; set; }

        /// <summary>
        /// Gets or sets the LP, null when the source does not say.
        /// </summary>
        public int? Lp { get; set; }

        /// <summary>
        /// Gets or sets the source: client (the League client), snapshots (JungleDiff's rank readings), admin or opgg.
        /// </summary>
        public string Source { get; set; } = string.Empty;
    }
}
