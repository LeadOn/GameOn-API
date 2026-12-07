// <copyright file="NuzlolBadge.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A tier badge earned on the mountain.
    /// </summary>
    public class NuzlolBadge
    {
        /// <summary>
        /// Gets or sets when it was earned.
        /// </summary>
        public DateTime On { get; set; }

        /// <summary>
        /// Gets or sets the run game that earned it.
        /// </summary>
        public int? GameNo { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the run started at or above that tier.
        /// </summary>
        public bool Initial { get; set; }
    }
}
