// <copyright file="ChallengePointsDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Models.DTOs
{
    using Newtonsoft.Json;

    /// <summary>
    /// A player's challenge points, as challenges-v1 serves them.
    /// </summary>
    public class ChallengePointsDto
    {
        /// <summary>
        /// Gets or sets the level reached (IRON to CHALLENGER, or NONE).
        /// </summary>
        [JsonProperty("level")]
        public string? Level { get; set; }

        /// <summary>
        /// Gets or sets the points earned.
        /// </summary>
        [JsonProperty("current")]
        public int Current { get; set; }

        /// <summary>
        /// Gets or sets the points available.
        /// </summary>
        [JsonProperty("max")]
        public int Max { get; set; }

        /// <summary>
        /// Gets or sets the share of players below, between 0 and 1.
        /// </summary>
        [JsonProperty("percentile")]
        public double? Percentile { get; set; }
    }
}
