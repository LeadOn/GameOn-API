// <copyright file="LoLGameParticipant.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System.Text.Json.Serialization;
    using GameOn.External.RiotGames.Models.DTOs;

    /// <summary>
    /// LoLGameParticipant class.
    /// </summary>
    public class LoLGameParticipant : ParticipantDto
    {
        /// <summary>
        /// Length of the puuid column.
        /// </summary>
        public const int PuuidMaxLength = 150;

        /// <summary>
        /// Length of the riot_id_game_name column.
        /// </summary>
        public const int RiotIdGameNameMaxLength = 150;

        /// <summary>
        /// Length of the riot_id_tagline column.
        /// </summary>
        public const int RiotIdTagLineMaxLength = 10;

        /// <summary>
        /// Gets or sets ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets Player ID.
        /// </summary>
        public int? PlayerId { get; set; }

        /// <summary>
        /// Gets or sets Match ID.
        /// </summary>
        public string MatchId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the keystone rune (first rune of the primary tree). Null on games imported before runes were kept.
        /// </summary>
        public int? PerkKeystone { get; set; }

        /// <summary>
        /// Gets or sets the primary rune tree.
        /// </summary>
        public int? PerkPrimaryStyle { get; set; }

        /// <summary>
        /// Gets or sets the secondary rune tree.
        /// </summary>
        public int? PerkSubStyle { get; set; }

        /// <summary>
        /// Gets or sets every rune picked, primary tree first, comma-separated.
        /// </summary>
        public string? PerkIds { get; set; }

        /// <summary>
        /// Gets or sets the stat shards (offense, flex, defense), comma-separated.
        /// </summary>
        public string? StatPerkIds { get; set; }

        /// <summary>
        /// Gets or sets Player.
        /// </summary>
        public virtual Player Player { get; set; } = null!;

        /// <summary>
        /// Gets or sets Game.
        /// </summary>
        [JsonIgnore]
        public virtual LoLGame Game { get; set; } = null!;

        /// <summary>
        /// Gets or sets the derived performance stats for this participant.
        /// </summary>
        public virtual LoLGameParticipantStat? Stats { get; set; }

        /// <summary>
        /// Gets or sets Riot's own derived "challenges" stats for this participant.
        /// </summary>
        public virtual LoLGameParticipantChallenge? Challenges { get; set; }

        /// <summary>
        /// Gets or sets the league points won or lost in this game. Only ever set on a tracked player's
        /// ranked game, and null whenever the change can't be pinned on this game alone.
        /// </summary>
        public virtual LoLGameParticipantRankChange? RankChange { get; set; }
    }
}