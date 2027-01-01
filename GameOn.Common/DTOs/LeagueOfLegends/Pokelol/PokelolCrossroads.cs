// <copyright file="PokelolCrossroads.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The two paths to choose from before the next game.
    /// </summary>
    public class PokelolCrossroads
    {
        /// <summary>
        /// Gets or sets when the team reached it.
        /// </summary>
        public DateTime On { get; set; }

        /// <summary>
        /// Gets or sets the two paths.
        /// </summary>
        public List<string> Paths { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the challenges of the path to the Pokémon Center, when it is one of the two: told before the choice.
        /// </summary>
        public List<PokelolTrial> Trials { get; set; } = new List<PokelolTrial>();
    }
}
