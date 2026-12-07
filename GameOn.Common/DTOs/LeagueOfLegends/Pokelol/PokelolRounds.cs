// <copyright file="PokelolRounds.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Capture rounds bookkeeping.
    /// </summary>
    public class PokelolRounds
    {
        /// <summary>
        /// Gets or sets how many capture games are waiting.
        /// </summary>
        public int Pending { get; set; }

        /// <summary>
        /// Gets or sets how many rounds opened over the run.
        /// </summary>
        public int Opened { get; set; }

        /// <summary>
        /// Gets or sets the wins during the run's placement games.
        /// </summary>
        public int PlacementWins { get; set; }

        /// <summary>
        /// Gets or sets the LP won since the last round.
        /// </summary>
        public int Progress { get; set; }
    }
}
