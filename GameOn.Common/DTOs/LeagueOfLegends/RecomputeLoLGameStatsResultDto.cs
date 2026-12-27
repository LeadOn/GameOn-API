// <copyright file="RecomputeLoLGameStatsResultDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// Summary returned after recomputing stored League of Legends match stats, ratings, and MVP/ACE.
    /// </summary>
    public class RecomputeLoLGameStatsResultDto
    {
        /// <summary>
        /// Gets or sets the number of matches processed.
        /// </summary>
        public int MatchesRecomputed { get; set; }

        /// <summary>
        /// Gets or sets the number of participants whose stats were recomputed.
        /// </summary>
        public int ParticipantsUpdated { get; set; }

        /// <summary>
        /// Gets or sets the number of matches whose MVP changed.
        /// </summary>
        public int MvpChanged { get; set; }

        /// <summary>
        /// Gets or sets the number of matches whose ACE changed.
        /// </summary>
        public int AceChanged { get; set; }
    }
}
