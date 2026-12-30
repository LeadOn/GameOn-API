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
        /// Gets or sets the place, from 1; null for a player whose runs were all played under earlier rules, listed after the others.
        /// </summary>
        public int? Position { get; set; }

        /// <summary>
        /// Gets or sets the player.
        /// </summary>
        public PokelolPlayerRefDto Player { get; set; } = new PokelolPlayerRefDto();

        /// <summary>
        /// Gets or sets the best run: under the current rules when the player has one, else under earlier ones.
        /// </summary>
        public PokelolRunCardDto BestRun { get; set; } = new PokelolRunCardDto();

        /// <summary>
        /// Gets or sets the runs being played, at most one per queue, the best one included.
        /// </summary>
        public List<PokelolRunCardDto> CurrentRuns { get; set; } = new List<PokelolRunCardDto>();

        /// <summary>
        /// Gets or sets how many runs the player started.
        /// </summary>
        public int Runs { get; set; }
    }
}
