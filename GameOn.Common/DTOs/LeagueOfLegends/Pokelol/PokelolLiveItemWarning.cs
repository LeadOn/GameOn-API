// <copyright file="PokelolLiveItemWarning.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// Items held outside the build during the game: what to change and how long is left.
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
        /// Gets or sets the game seconds left to change them. 0 once the delay ran out.
        /// </summary>
        public int SecondsLeft { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the delay ran out: the game earns nothing.
        /// </summary>
        public bool Late { get; set; }
    }
}
