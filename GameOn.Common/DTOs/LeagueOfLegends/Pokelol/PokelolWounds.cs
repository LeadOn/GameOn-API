// <copyright file="PokelolWounds.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// What a game cost the champion played in health points (from rules version 6).
    /// </summary>
    public class PokelolWounds
    {
        /// <summary>
        /// Gets or sets the health points lost, everything counted.
        /// </summary>
        public int Lost { get; set; }

        /// <summary>
        /// Gets or sets the health points left after the game.
        /// </summary>
        public int Left { get; set; }

        /// <summary>
        /// Gets or sets what the deaths were multiplied by: 1 in a win.
        /// </summary>
        public int Factor { get; set; } = 1;

        /// <summary>
        /// Gets or sets the deaths that were a critical hit.
        /// </summary>
        public int Criticals { get; set; }

        /// <summary>
        /// Gets or sets the deaths dodged, which cost nothing.
        /// </summary>
        public int Dodges { get; set; }

        /// <summary>
        /// Gets or sets the health points lost to the poison or the burn it had.
        /// </summary>
        public int Ailment { get; set; }

        /// <summary>
        /// Gets or sets the health points lost to a blizzard.
        /// </summary>
        public int Blizzard { get; set; }

        /// <summary>
        /// Gets or sets what the champion caught in this game: poison, burn or freeze; null for nothing.
        /// </summary>
        public string? Caught { get; set; }

        /// <summary>
        /// Gets or sets the health points a missed challenge took.
        /// </summary>
        public int Trial { get; set; }

        /// <summary>
        /// Gets or sets the health points given back after the game: an item held, a weather its region likes.
        /// </summary>
        public int Healed { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the item held kept the champion alive, at one health point.
        /// </summary>
        public bool Saved { get; set; }
    }
}
