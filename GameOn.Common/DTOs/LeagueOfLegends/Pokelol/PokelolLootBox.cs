// <copyright file="PokelolLootBox.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;

    /// <summary>
    /// A chest earned by meeting an objective. What it holds is drawn when the player opens it.
    /// </summary>
    public class PokelolLootBox
    {
        /// <summary>
        /// Gets or sets the chest ID.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the game that earned it.
        /// </summary>
        public int GameNo { get; set; }

        /// <summary>
        /// Gets or sets the objective met, in French.
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when it was opened, null while it is closed.
        /// </summary>
        public DateTime? OpenedOn { get; set; }

        /// <summary>
        /// Gets or sets the item it held, null while it is closed.
        /// </summary>
        public string? Item { get; set; }
    }
}
