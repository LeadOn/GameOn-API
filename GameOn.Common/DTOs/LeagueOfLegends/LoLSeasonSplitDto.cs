// <copyright file="LoLSeasonSplitDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLSeasonSplitDto class. One split of a ranked season.
    /// </summary>
    public class LoLSeasonSplitDto
    {
        /// <summary>
        /// Gets or sets Riot's season ID.
        /// </summary>
        public int SeasonId { get; set; }

        /// <summary>
        /// Gets or sets the split's name (« 2026 · Split 3 », or the season's own before 2023).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when it starts (UTC).
        /// </summary>
        public DateTime StartsOn { get; set; }

        /// <summary>
        /// Gets or sets when it ends (UTC).
        /// </summary>
        public DateTime EndsOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether it runs now.
        /// </summary>
        public bool Current { get; set; }

        /// <summary>
        /// Gets or sets the highest rank reached in it.
        /// </summary>
        public LoLSeasonRankDto? Peak { get; set; }

        /// <summary>
        /// Gets or sets the rank at its end, null while it runs or when unknown.
        /// </summary>
        public LoLSeasonRankDto? End { get; set; }

        /// <summary>
        /// Gets or sets ranked wins in this split (cumulative across a no-reset year), when known.
        /// </summary>
        public int? Wins { get; set; }

        /// <summary>
        /// Gets or sets ranked losses in this split (cumulative across a no-reset year), when known.
        /// </summary>
        public int? Losses { get; set; }

        /// <summary>
        /// Gets or sets Riot's numeric champion ID of the most played ranked champion, when known.
        /// </summary>
        public int? MainChampionId { get; set; }

        /// <summary>
        /// Gets or sets the name of the most played ranked champion, when known.
        /// </summary>
        public string? MainChampionName { get; set; }

        /// <summary>
        /// Gets or sets games played on <see cref="MainChampionName"/>, when known.
        /// </summary>
        public int? MainChampionGames { get; set; }

        /// <summary>
        /// Gets or sets wins on <see cref="MainChampionName"/>, when known.
        /// </summary>
        public int? MainChampionWins { get; set; }
    }
}
