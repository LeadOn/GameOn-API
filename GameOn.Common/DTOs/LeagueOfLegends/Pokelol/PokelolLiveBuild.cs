// <copyright file="PokelolLiveBuild.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// What the champion played must follow during the game: its build, summoner spells and rune page, with what
    /// its levels added. Drawn by the desktop app's in-game overlay.
    /// </summary>
    public class PokelolLiveBuild
    {
        /// <summary>
        /// Gets or sets the champion's UID in the run.
        /// </summary>
        public string Uid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion's Data Dragon id ("MonkeyKing"), for its icon.
        /// </summary>
        public string ChampionId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name shown, its nickname first.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets its level in the run.
        /// </summary>
        public int Level { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether it is a shiny, which plays whatever it likes.
        /// </summary>
        public bool Shiny { get; set; }

        /// <summary>
        /// Gets or sets the imposed archetype.
        /// </summary>
        public string? Archetype { get; set; }

        /// <summary>
        /// Gets or sets the imposed build: items, summoner spells, rune page.
        /// </summary>
        public PokelolKit Kit { get; set; } = new PokelolKit();

        /// <summary>
        /// Gets or sets the second build unlocked at level 8, if any.
        /// </summary>
        public PokelolKit? Kit2 { get; set; }

        /// <summary>
        /// Gets or sets the extra items allowed (0 for an empty slot).
        /// </summary>
        public List<int> ExtraItems { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the second keystone allowed, if any.
        /// </summary>
        public int? ExtraKeystone { get; set; }

        /// <summary>
        /// Gets or sets the extra summoner spells allowed (0 for a slot not chosen yet).
        /// </summary>
        public List<int> ExtraSpells { get; set; } = new List<int>();
    }
}
