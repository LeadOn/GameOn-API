// <copyright file="LeagueListDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Models.DTOs
{
    using Newtonsoft.Json;

    /// <summary>
    /// An apex league (Master, Grandmaster or Challenger) of one queue, as league-v4 serves it.
    /// </summary>
    public class LeagueListDto
    {
        /// <summary>
        /// Gets or sets the tier.
        /// </summary>
        [JsonProperty("tier")]
        public string? Tier { get; set; }

        /// <summary>
        /// Gets or sets the queue.
        /// </summary>
        [JsonProperty("queue")]
        public string? Queue { get; set; }

        /// <summary>
        /// Gets or sets the players of the league.
        /// </summary>
        [JsonProperty("entries")]
        public List<LeagueItemDto> Entries { get; set; } = new List<LeagueItemDto>();
    }
}
