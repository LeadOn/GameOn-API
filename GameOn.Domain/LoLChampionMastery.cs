// <copyright file="LoLChampionMastery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// An account's mastery of one champion, from champion-mastery-v4. Replaced whole on every refresh.
    /// </summary>
    public class LoLChampionMastery
    {
        /// <summary>
        /// Gets or sets the primary key ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the account (player) ID.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the champion ID (Data Dragon's key).
        /// </summary>
        public int ChampionId { get; set; }

        /// <summary>
        /// Gets or sets the mastery level.
        /// </summary>
        public int Level { get; set; }

        /// <summary>
        /// Gets or sets the mastery points.
        /// </summary>
        public int Points { get; set; }

        /// <summary>
        /// Gets or sets when the champion was last played (UTC), null when Riot does not say.
        /// </summary>
        public DateTime? LastPlayedOn { get; set; }

        /// <summary>
        /// Gets or sets the season milestone reached on the champion.
        /// </summary>
        public int SeasonMilestone { get; set; }

        /// <summary>
        /// Gets or sets the marks of mastery the next level requires.
        /// </summary>
        public int MarksRequired { get; set; }

        /// <summary>
        /// Gets or sets the marks of mastery earned towards the next level.
        /// </summary>
        public int MarksEarned { get; set; }

        /// <summary>
        /// Gets or sets when this row was read (UTC).
        /// </summary>
        public DateTime ReadOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the account.
        /// </summary>
        [JsonIgnore]
        public virtual Player Player { get; set; } = null!;
    }
}
