// <copyright file="LeagueOfLegendsRankHistory.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// League of Legends rank snapshot for a player and queue.
    /// </summary>
    public class LeagueOfLegendsRankHistory
    {
        /// <summary>
        /// Longest tier name (covers GRANDMASTER at 11 characters).
        /// </summary>
        public const int TierMaxLength = 20;

        /// <summary>
        /// Gets or sets ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets player's ID.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets player's Queue Type.
        /// </summary>
        public string QueueType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets Tier.
        /// </summary>
        public string Tier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets Rank.
        /// </summary>
        public string Rank { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets League Points.
        /// </summary>
        public int LeaguePoints { get; set; }

        /// <summary>
        /// Gets or sets Wins.
        /// </summary>
        public int Wins { get; set; }

        /// <summary>
        /// Gets or sets Losses.
        /// </summary>
        public int Losses { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a player is on Hot streak or not.
        /// </summary>
        public bool HotStreak { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether a player is a veteran or not.
        /// </summary>
        public bool Veteran { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether a player is a fresh blood or not.
        /// </summary>
        public bool FreshBlood { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether a player is inactive or not.
        /// </summary>
        public bool Inactive { get; set; } = false;

        /// <summary>
        /// Gets or sets the season (Riot's season ID, one per split since 2023) this snapshot belongs to.
        /// </summary>
        public int? SeasonId { get; set; }

        /// <summary>
        /// Gets or sets player's creation date.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the player.
        /// </summary>
        public virtual Player Player { get; set; } = null!;

        /// <summary>
        /// Gets or sets the season this snapshot belongs to.
        /// </summary>
        [JsonIgnore]
        public virtual LoLSeason? Season { get; set; }
    }
}
