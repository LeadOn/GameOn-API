// <copyright file="PokelolChampionStats.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What a champion did over the run's counted games.
    /// </summary>
    public class PokelolChampionStats
    {
        /// <summary>
        /// Gets or sets the games played.
        /// </summary>
        public int Games { get; set; }

        /// <summary>
        /// Gets or sets the wins.
        /// </summary>
        public int Wins { get; set; }

        /// <summary>
        /// Gets or sets the losses.
        /// </summary>
        public int Losses { get; set; }

        /// <summary>
        /// Gets or sets the games it was the MVP of; null on a champion saved before they were counted (filled when the run is read).
        /// </summary>
        public int? Mvps { get; set; }

        /// <summary>
        /// Gets or sets the kills.
        /// </summary>
        public int Kills { get; set; }

        /// <summary>
        /// Gets or sets the deaths.
        /// </summary>
        public int Deaths { get; set; }

        /// <summary>
        /// Gets or sets the assists.
        /// </summary>
        public int Assists { get; set; }

        /// <summary>
        /// Gets or sets the creep score.
        /// </summary>
        public int Cs { get; set; }

        /// <summary>
        /// Gets or sets the damage dealt to champions.
        /// </summary>
        public long Damage { get; set; }

        /// <summary>
        /// Gets or sets the vision score.
        /// </summary>
        public int Vision { get; set; }

        /// <summary>
        /// Gets or sets the time played, in seconds.
        /// </summary>
        public int Duration { get; set; }

        /// <summary>
        /// Gets or sets the LP won or lost with it.
        /// </summary>
        public int Lp { get; set; }
    }
}
