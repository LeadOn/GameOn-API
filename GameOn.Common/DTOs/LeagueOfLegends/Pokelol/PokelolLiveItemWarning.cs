// <copyright file="PokelolLiveItemWarning.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// Items held outside the build during the game: a warning only, the game being judged on the items it ends with.
    /// </summary>
    public class PokelolLiveItemWarning
    {
        /// <summary>
        /// Gets or sets the items outside the build.
        /// </summary>
        public List<int> Items { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets their names, in French.
        /// </summary>
        public List<string> Names { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the game seconds left to change them. Always 0 since 2026-12-10: the warning no longer counts
        /// down (kept for the pages that still read it).
        /// </summary>
        public int SecondsLeft { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the delay ran out. Always false since 2026-12-10: an item held during
        /// the game no longer costs the game by itself.
        /// </summary>
        public bool Late { get; set; }
    }
}
