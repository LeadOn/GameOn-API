// <copyright file="LoLClientRankReadingDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLClientRankReadingDto class. One rank reading of one ranked queue, as the League client serves it
    /// (<c>/lol-ranked/v1/current-ranked-stats</c>).
    /// </summary>
    public class LoLClientRankReadingDto
    {
        /// <summary>
        /// Gets or sets the tier (e.g. "GOLD").
        /// </summary>
        public string Tier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the division (e.g. "II"; "NA" from Master upwards).
        /// </summary>
        public string Division { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the league points.
        /// </summary>
        public int LeaguePoints { get; set; }

        /// <summary>
        /// Gets or sets the wins counter.
        /// </summary>
        public int Wins { get; set; }

        /// <summary>
        /// Gets or sets the losses counter.
        /// </summary>
        public int Losses { get; set; }
    }
}
