// <copyright file="LoLRankedSeasonDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLRankedSeasonDto class. A ranked season (the splits between two rank resets) of one queue.
    /// </summary>
    public class LoLRankedSeasonDto
    {
        /// <summary>
        /// Gets or sets the ranked season's name (« S2026 », « S2024 S3 »).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether it runs now.
        /// </summary>
        public bool Current { get; set; }

        /// <summary>
        /// Gets or sets when it starts (UTC).
        /// </summary>
        public DateTime StartsOn { get; set; }

        /// <summary>
        /// Gets or sets when it ends (UTC).
        /// </summary>
        public DateTime EndsOn { get; set; }

        /// <summary>
        /// Gets or sets the rank at its end, null while it runs or when unknown.
        /// </summary>
        public LoLSeasonRankDto? End { get; set; }

        /// <summary>
        /// Gets or sets the highest rank reached in it.
        /// </summary>
        public LoLSeasonRankDto? Peak { get; set; }

        /// <summary>
        /// Gets or sets the lowest rank read in it, from JungleDiff's rank readings only.
        /// </summary>
        public LoLSeasonRankDto? Lowest { get; set; }

        /// <summary>
        /// Gets or sets ranked wins in this season, when known.
        /// </summary>
        public int? Wins { get; set; }

        /// <summary>
        /// Gets or sets ranked losses in this season, when known.
        /// </summary>
        public int? Losses { get; set; }

        /// <summary>
        /// Gets or sets Riot's numeric champion ID of the most played ranked champion in this season, when known.
        /// </summary>
        public int? MainChampionId { get; set; }

        /// <summary>
        /// Gets or sets the name of the most played ranked champion in this season, when known.
        /// </summary>
        public string? MainChampionName { get; set; }

        /// <summary>
        /// Gets or sets games played on <see cref="MainChampionName"/> in this season, when known.
        /// </summary>
        public int? MainChampionGames { get; set; }

        /// <summary>
        /// Gets or sets wins on <see cref="MainChampionName"/> in this season, when known.
        /// </summary>
        public int? MainChampionWins { get; set; }

        /// <summary>
        /// Gets or sets its splits with something known, the latest first.
        /// </summary>
        public List<LoLSeasonSplitDto> Splits { get; set; } = new List<LoLSeasonSplitDto>();
    }
}
