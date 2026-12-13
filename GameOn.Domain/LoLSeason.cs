// <copyright file="LoLSeason.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A League of Legends season as Riot numbers it: since 2023 one per split. Several make one ranked
    /// season (the period between two rank resets), named by <see cref="RankedSeason"/>.
    /// </summary>
    public class LoLSeason
    {
        /// <summary>
        /// Longest ranked season name.
        /// </summary>
        public const int RankedSeasonMaxLength = 20;

        /// <summary>
        /// Gets or sets Riot's season ID (the League client's <c>seasonId</c>), also the key.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets when the season starts (UTC).
        /// </summary>
        public DateTime StartsOn { get; set; }

        /// <summary>
        /// Gets or sets when the season ends (UTC).
        /// </summary>
        public DateTime EndsOn { get; set; }

        /// <summary>
        /// Gets or sets the year the season belongs to.
        /// </summary>
        public int Year { get; set; }

        /// <summary>
        /// Gets or sets the split within the year, null before 2023 (one season a year).
        /// </summary>
        public int? Split { get; set; }

        /// <summary>
        /// Gets or sets the ranked season this split belongs to (« S2026 », « S2024 S3 », « S9 »): the splits
        /// between two rank resets. Written by hand, since nothing Riot serves says where a reset falls.
        /// </summary>
        public string RankedSeason { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the accounts' ranks in this season.
        /// </summary>
        [JsonIgnore]
        public virtual List<LoLRankedSeason> Ranks { get; set; } = null!;
    }
}
