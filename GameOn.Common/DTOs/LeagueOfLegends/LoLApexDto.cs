// <copyright file="LoLApexDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLApexDto class. The apex tiers of one queue, as last read from league-v4.
    /// </summary>
    public class LoLApexDto
    {
        /// <summary>
        /// Gets or sets the day of the reading (UTC date).
        /// </summary>
        public DateTime Day { get; set; }

        /// <summary>
        /// Gets or sets the queue.
        /// </summary>
        public string QueueType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the tiers, Grandmaster first.
        /// </summary>
        public List<LoLApexTierDto> Tiers { get; set; } = new List<LoLApexTierDto>();
    }
}
