// <copyright file="PerkStatsDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Models.DTOs
{
    using Newtonsoft.Json;

    /// <summary>
    /// Stat shards of a match-v5 participant.
    /// </summary>
    public class PerkStatsDto
    {
        /// <summary>
        /// Gets or sets the defense shard.
        /// </summary>
        [JsonProperty("defense")]
        public int Defense { get; set; }

        /// <summary>
        /// Gets or sets the flex shard.
        /// </summary>
        [JsonProperty("flex")]
        public int Flex { get; set; }

        /// <summary>
        /// Gets or sets the offense shard.
        /// </summary>
        [JsonProperty("offense")]
        public int Offense { get; set; }
    }
}
