// <copyright file="NuzlolLeaderboardEntryDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A crew member's place on the survival leaderboard.
    /// </summary>
    public class NuzlolLeaderboardEntryDto
    {
        /// <summary>
        /// Gets or sets the place, from 1.
        /// </summary>
        public int Position { get; set; }

        /// <summary>
        /// Gets or sets the player.
        /// </summary>
        public NuzlolPlayerRefDto Player { get; set; } = new NuzlolPlayerRefDto();

        /// <summary>
        /// Gets or sets the run that survived the longest.
        /// </summary>
        public NuzlolRunCardDto BestRun { get; set; } = new NuzlolRunCardDto();

        /// <summary>
        /// Gets or sets the run being played, when it is not the best one.
        /// </summary>
        public NuzlolRunCardDto? CurrentRun { get; set; }

        /// <summary>
        /// Gets or sets how many runs the player started.
        /// </summary>
        public int Runs { get; set; }
    }
}
