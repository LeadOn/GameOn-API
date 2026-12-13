// <copyright file="LeagueItemDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Models.DTOs
{
    using Newtonsoft.Json;

    /// <summary>
    /// One player of an apex league, as league-v4 serves it. Only the LP are read.
    /// </summary>
    public class LeagueItemDto
    {
        /// <summary>
        /// Gets or sets the league points.
        /// </summary>
        [JsonProperty("leaguePoints")]
        public int LeaguePoints { get; set; }
    }
}
