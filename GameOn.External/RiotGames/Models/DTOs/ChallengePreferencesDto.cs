// <copyright file="ChallengePreferencesDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Models.DTOs
{
    using Newtonsoft.Json;

    /// <summary>
    /// What a player shows on their profile, as challenges-v1 serves it.
    /// </summary>
    public class ChallengePreferencesDto
    {
        /// <summary>
        /// Gets or sets the title worn, as its item ID (empty when none).
        /// </summary>
        [JsonProperty("title")]
        public string? Title { get; set; }
    }
}
