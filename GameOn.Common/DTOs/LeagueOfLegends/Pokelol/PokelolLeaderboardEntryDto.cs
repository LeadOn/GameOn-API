// <copyright file="PokelolLeaderboardEntryDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A crew member's place on the survival leaderboard.
    /// </summary>
    public class PokelolLeaderboardEntryDto
    {
        /// <summary>
        /// Gets or sets the place, from 1.
        /// </summary>
        public int Position { get; set; }

        /// <summary>
        /// Gets or sets the player.
        /// </summary>
        public PokelolPlayerRefDto Player { get; set; } = new PokelolPlayerRefDto();

        /// <summary>
        /// Gets or sets the run that survived the longest.
        /// </summary>
        public PokelolRunCardDto BestRun { get; set; } = new PokelolRunCardDto();

        /// <summary>
        /// Gets or sets the run being played, when it is not the best one.
        /// </summary>
        public PokelolRunCardDto? CurrentRun { get; set; }

        /// <summary>
        /// Gets or sets how many runs the player started.
        /// </summary>
        public int Runs { get; set; }
    }
}
