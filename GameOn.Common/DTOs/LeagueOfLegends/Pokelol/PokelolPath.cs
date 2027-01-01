// <copyright file="PokelolPath.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The path taken at a crossroads.
    /// </summary>
    public class PokelolPath
    {
        /// <summary>
        /// Gets or sets the path.
        /// </summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when it was taken.
        /// </summary>
        public DateTime On { get; set; }

        /// <summary>
        /// Gets or sets the games that count left on it.
        /// </summary>
        public int Left { get; set; }

        /// <summary>
        /// Gets or sets the weather before the storm of the cave: a game going on when it was chosen ends under it.
        /// </summary>
        public PokelolWeather? SkyBefore { get; set; }

        /// <summary>
        /// Gets or sets its challenges, one per game (the path to the Pokémon Center only).
        /// </summary>
        public List<PokelolTrial> Trials { get; set; } = new List<PokelolTrial>();
    }
}
