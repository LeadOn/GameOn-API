// <copyright file="PokelolBuildCheck.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The end-of-game check of the imposed build.
    /// </summary>
    public class PokelolBuildCheck
    {
        /// <summary>
        /// Gets or sets a value indicating whether the build was respected.
        /// </summary>
        public bool Ok { get; set; }

        /// <summary>
        /// Gets or sets the finished items outside the build.
        /// </summary>
        public List<int> BadItems { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the keystone played when it was not allowed.
        /// </summary>
        public int? BadKeystone { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the rest of the rune page (trees, runes, shards) differs from the
        /// one imposed.
        /// </summary>
        public bool BadRunes { get; set; }

        /// <summary>
        /// Gets or sets the summoner spells taken outside the ones allowed.
        /// </summary>
        public List<int> BadSpells { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the items kept more than two minutes outside the build during the game (desktop app), on games
        /// applied before 2026-12-10: the live check only warns since.
        /// </summary>
        public List<int> LateItems { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the archetype imposed, when the archetype itself failed.
        /// </summary>
        public string? Archetype { get; set; }

        /// <summary>
        /// Gets or sets the archetype actually played.
        /// </summary>
        public string? Actual { get; set; }
    }
}
