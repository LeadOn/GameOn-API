// <copyright file="LoLRankedSeason.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// An account's rank over one season (a split since 2023) in one queue: its peak, and its end once the
    /// season is over. What Riot's public API never serves: read from the League client, or set by an admin.
    /// The lowest rank is never stored, it is computed from <see cref="LeagueOfLegendsRankHistory"/>.
    /// </summary>
    public class LoLRankedSeason
    {
        /// <summary>
        /// Longest queue type.
        /// </summary>
        public const int QueueTypeMaxLength = 30;

        /// <summary>
        /// Longest tier.
        /// </summary>
        public const int TierMaxLength = 20;

        /// <summary>
        /// Longest division.
        /// </summary>
        public const int DivisionMaxLength = 5;

        /// <summary>
        /// Longest source.
        /// </summary>
        public const int SourceMaxLength = 10;

        /// <summary>
        /// Longest main champion name.
        /// </summary>
        public const int MainChampionNameMaxLength = 50;

        /// <summary>
        /// The source of a row read from the League client.
        /// </summary>
        public const string ClientSource = "client";

        /// <summary>
        /// The source of a row an admin wrote.
        /// </summary>
        public const string AdminSource = "admin";

        /// <summary>
        /// The source of a row imported from OP.GG.
        /// </summary>
        public const string OpggSource = "opgg";

        /// <summary>
        /// Gets or sets the primary key ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the account (player) ID.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the queue (RANKED_SOLO_5x5 or RANKED_FLEX_SR).
        /// </summary>
        public string QueueType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the season (Riot's season ID).
        /// </summary>
        public int SeasonId { get; set; }

        /// <summary>
        /// Gets or sets the tier at the end of the season, null while it runs or when unknown.
        /// </summary>
        public string? EndTier { get; set; }

        /// <summary>
        /// Gets or sets the division at the end of the season (league-v4's way: « I » from Master up).
        /// </summary>
        public string? EndDivision { get; set; }

        /// <summary>
        /// Gets or sets the LP at the end of the season, when known.
        /// </summary>
        public int? EndLp { get; set; }

        /// <summary>
        /// Gets or sets the highest tier reached in the season.
        /// </summary>
        public string? HighestTier { get; set; }

        /// <summary>
        /// Gets or sets the highest division reached in the season.
        /// </summary>
        public string? HighestDivision { get; set; }

        /// <summary>
        /// Gets or sets the LP of the highest rank, when known (the client does not say).
        /// </summary>
        public int? HighestLp { get; set; }

        /// <summary>
        /// Gets or sets ranked wins recorded for this season and queue, when known (e.g. from OP.GG).
        /// </summary>
        public int? Wins { get; set; }

        /// <summary>
        /// Gets or sets ranked losses recorded for this season and queue, when known (e.g. from OP.GG).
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
        /// Gets or sets where the row comes from: <see cref="ClientSource"/>, <see cref="AdminSource"/> or
        /// <see cref="OpggSource"/>.
        /// </summary>
        public string Source { get; set; } = ClientSource;

        /// <summary>
        /// Gets or sets when the row was last written (UTC).
        /// </summary>
        public DateTime ReadOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the account.
        /// </summary>
        [JsonIgnore]
        public virtual Player Player { get; set; } = null!;

        /// <summary>
        /// Gets or sets the season.
        /// </summary>
        [JsonIgnore]
        public virtual LoLSeason Season { get; set; } = null!;
    }
}
