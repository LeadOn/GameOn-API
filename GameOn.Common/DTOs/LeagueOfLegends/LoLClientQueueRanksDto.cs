// <copyright file="LoLClientQueueRanksDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLClientQueueRanksDto class. What the League client says of one ranked queue beyond the current rank.
    /// </summary>
    public class LoLClientQueueRanksDto
    {
        /// <summary>
        /// Gets or sets the queue (RANKED_SOLO_5x5 or RANKED_FLEX_SR).
        /// </summary>
        public string QueueType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the highest tier of the current split (empty, NONE or UNRANKED when none).
        /// </summary>
        public string? HighestTier { get; set; }

        /// <summary>
        /// Gets or sets the highest division of the current split (NA from Master up).
        /// </summary>
        public string? HighestDivision { get; set; }

        /// <summary>
        /// Gets or sets the tier at the end of the previous split.
        /// </summary>
        public string? PreviousEndTier { get; set; }

        /// <summary>
        /// Gets or sets the division at the end of the previous split.
        /// </summary>
        public string? PreviousEndDivision { get; set; }

        /// <summary>
        /// Gets or sets the highest tier of the previous split.
        /// </summary>
        public string? PreviousHighestTier { get; set; }

        /// <summary>
        /// Gets or sets the highest division of the previous split.
        /// </summary>
        public string? PreviousHighestDivision { get; set; }
    }
}
