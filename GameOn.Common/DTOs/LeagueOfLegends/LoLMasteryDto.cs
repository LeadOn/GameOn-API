// <copyright file="LoLMasteryDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLMasteryDto class. An account's champion mastery, read from Riot by a job.
    /// </summary>
    public class LoLMasteryDto
    {
        /// <summary>
        /// Gets or sets when it was read (UTC).
        /// </summary>
        public DateTime ReadOn { get; set; }

        /// <summary>
        /// Gets or sets how many champions have mastery points.
        /// </summary>
        public int ChampionCount { get; set; }

        /// <summary>
        /// Gets or sets the mastery points over every champion.
        /// </summary>
        public long TotalPoints { get; set; }

        /// <summary>
        /// Gets or sets the sum of the mastery levels (Riot's mastery score).
        /// </summary>
        public int TotalLevel { get; set; }

        /// <summary>
        /// Gets or sets the champions, most points first, cut at the limit asked.
        /// </summary>
        public List<LoLChampionMasteryDto> Champions { get; set; } = new List<LoLChampionMasteryDto>();
    }
}
