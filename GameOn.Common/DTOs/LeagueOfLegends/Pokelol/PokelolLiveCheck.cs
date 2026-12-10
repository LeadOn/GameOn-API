// <copyright file="PokelolLiveCheck.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// The items checked during the game in progress (desktop app): since when the player holds items outside the
    /// build, and whether the two minutes to change them ran out.
    /// </summary>
    public class PokelolLiveCheck
    {
        /// <summary>
        /// Gets or sets the Riot game ID.
        /// </summary>
        public string GameId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the game time, in seconds, the items outside the build were first seen at. Null while the
        /// build is respected.
        /// </summary>
        public int? BadSince { get; set; }

        /// <summary>
        /// Gets or sets the items outside the build seen last.
        /// </summary>
        public List<int> BadItems { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the items kept past the delay. No longer filled since 2026-12-10 (the live check only warns):
        /// kept so that the runs stored before still read.
        /// </summary>
        public List<int> LateItems { get; set; } = new List<int>();
    }
}
