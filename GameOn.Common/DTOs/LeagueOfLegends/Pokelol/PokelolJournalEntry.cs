// <copyright file="PokelolJournalEntry.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// One line of a run's journal.
    /// </summary>
    public class PokelolJournalEntry
    {
        /// <summary>
        /// Gets or sets the entry ID, increasing.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets when it happened.
        /// </summary>
        public DateTime On { get; set; }

        /// <summary>
        /// Gets or sets the kind of event (victory, defeat, death, capture, drop, level...).
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the text, in French.
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the run game it belongs to.
        /// </summary>
        public int? GameNo { get; set; }

        /// <summary>
        /// Gets or sets the run champion it is about.
        /// </summary>
        public string? Champ { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game was won (warnings on games that did not count).
        /// </summary>
        public bool? Win { get; set; }

        /// <summary>
        /// Gets or sets the tier reached (badges).
        /// </summary>
        public string? Tier { get; set; }
    }
}
