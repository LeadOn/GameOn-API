// <copyright file="PokelolEggPreviewDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What an egg from the parents chosen so far could hatch, worked out as the buy would. A preview only: the
    /// egg's pool is fixed when it is laid, after the parents drawn at random (if any) join the chosen ones.
    /// </summary>
    public class PokelolEggPreviewDto
    {
        /// <summary>
        /// Gets or sets the parents chosen, with their position and region.
        /// </summary>
        public List<PokelolEggParent> Parents { get; set; } = new List<PokelolEggParent>();

        /// <summary>
        /// Gets or sets the parents' main positions (TOP, JUNGLE, MID, ADC, SUPPORT).
        /// </summary>
        public List<string> Roles { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the parents' region slugs.
        /// </summary>
        public List<string> Regions { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the parents' region names, in French.
        /// </summary>
        public List<string> RegionNames { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the keys of the champions that could hatch: not yet in the run, sharing a parent's position
        /// or region.
        /// </summary>
        public List<string> Pool { get; set; } = new List<string>();
    }
}
