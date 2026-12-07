// <copyright file="NuzlolPerksUsed.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// One-time level perks already spent by a champion.
    /// </summary>
    public class NuzlolPerksUsed
    {
        /// <summary>
        /// Gets or sets a value indicating whether the level 2 keystone change was used.
        /// </summary>
        public bool Runes { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the level 5 build change was used.
        /// </summary>
        public bool Build { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the level 8 second build was used.
        /// </summary>
        public bool Second { get; set; }
    }
}
