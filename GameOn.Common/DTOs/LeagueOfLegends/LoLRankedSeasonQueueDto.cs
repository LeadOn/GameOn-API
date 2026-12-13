// <copyright file="LoLRankedSeasonQueueDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLRankedSeasonQueueDto class. The ranked seasons of one queue.
    /// </summary>
    public class LoLRankedSeasonQueueDto
    {
        /// <summary>
        /// Gets or sets the queue (RANKED_SOLO_5x5 or RANKED_FLEX_SR).
        /// </summary>
        public string QueueType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the ranked seasons with something known, the latest first.
        /// </summary>
        public List<LoLRankedSeasonDto> Seasons { get; set; } = new List<LoLRankedSeasonDto>();
    }
}
