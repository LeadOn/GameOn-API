// <copyright file="LoLRankedSeasonsDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLRankedSeasonsDto class. An account's ranks season by season.
    /// </summary>
    public class LoLRankedSeasonsDto
    {
        /// <summary>
        /// Gets or sets the queues, Solo/Duo first. A queue without anything known is left out.
        /// </summary>
        public List<LoLRankedSeasonQueueDto> Queues { get; set; } = new List<LoLRankedSeasonQueueDto>();
    }
}
