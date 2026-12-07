// <copyright file="PokelolRunSummaryDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A run's report: survival (the score runs are compared on), average elo, peak, captures.
    /// </summary>
    public class PokelolRunSummaryDto
    {
        /// <summary>
        /// Gets or sets the games survived (games that counted).
        /// </summary>
        public int Survived { get; set; }

        /// <summary>
        /// Gets or sets the wins.
        /// </summary>
        public int Wins { get; set; }

        /// <summary>
        /// Gets or sets the losses.
        /// </summary>
        public int Losses { get; set; }

        /// <summary>
        /// Gets or sets the days the run lasted.
        /// </summary>
        public int Days { get; set; }

        /// <summary>
        /// Gets or sets the average absolute LP after each counted game (null in normal games).
        /// </summary>
        public int? AvgAbs { get; set; }

        /// <summary>
        /// Gets or sets the average elo, in French.
        /// </summary>
        public string AvgElo { get; set; } = "—";

        /// <summary>
        /// Gets or sets the peak, in French.
        /// </summary>
        public string PeakElo { get; set; } = "—";

        /// <summary>
        /// Gets or sets the champions alive.
        /// </summary>
        public int Alive { get; set; }

        /// <summary>
        /// Gets or sets the champions fallen.
        /// </summary>
        public int Fallen { get; set; }

        /// <summary>
        /// Gets or sets every champion the run had.
        /// </summary>
        public int Champions { get; set; }

        /// <summary>
        /// Gets or sets the captures.
        /// </summary>
        public int Captures { get; set; }

        /// <summary>
        /// Gets or sets the kill drops.
        /// </summary>
        public int Drops { get; set; }

        /// <summary>
        /// Gets or sets the champions hatched.
        /// </summary>
        public int Eggs { get; set; }

        /// <summary>
        /// Gets or sets the shinies.
        /// </summary>
        public int Shinies { get; set; }

        /// <summary>
        /// Gets or sets the best win streak.
        /// </summary>
        public int BestStreak { get; set; }

        /// <summary>
        /// Gets or sets the highest level reached.
        /// </summary>
        public int MaxLevel { get; set; }
    }
}
