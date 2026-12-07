// <copyright file="PokelolRank.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A League rank: tier, division and LP.
    /// </summary>
    public class PokelolRank
    {
        /// <summary>
        /// Gets or sets the tier, upper case (IRON ... CHALLENGER).
        /// </summary>
        public string Tier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the division (IV ... I), meaningless from Master up.
        /// </summary>
        public string Division { get; set; } = "IV";

        /// <summary>
        /// Gets or sets the league points.
        /// </summary>
        public int Lp { get; set; }
    }
}
