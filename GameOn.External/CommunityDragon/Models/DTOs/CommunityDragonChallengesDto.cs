// <copyright file="CommunityDragonChallengesDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.CommunityDragon.Models.DTOs
{
    using System.Collections.Generic;
    using Newtonsoft.Json;

    /// <summary>
    /// Community Dragon's challenges.json. Only the titles are read.
    /// </summary>
    public class CommunityDragonChallengesDto
    {
        /// <summary>
        /// Gets or sets the titles, keyed by their content ID.
        /// </summary>
        [JsonProperty("titles")]
        public Dictionary<string, CommunityDragonTitleDto> Titles { get; set; } = new Dictionary<string, CommunityDragonTitleDto>();
    }
}
