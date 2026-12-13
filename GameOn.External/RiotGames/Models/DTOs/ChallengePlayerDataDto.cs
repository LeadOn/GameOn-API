// <copyright file="ChallengePlayerDataDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Models.DTOs
{
    using Newtonsoft.Json;

    /// <summary>
    /// A player's challenges, as challenges-v1 serves them. Only what JungleDiff keeps is read.
    /// </summary>
    public class ChallengePlayerDataDto
    {
        /// <summary>
        /// Gets or sets the total points.
        /// </summary>
        [JsonProperty("totalPoints")]
        public ChallengePointsDto? TotalPoints { get; set; }

        /// <summary>
        /// Gets or sets the profile preferences.
        /// </summary>
        [JsonProperty("preferences")]
        public ChallengePreferencesDto? Preferences { get; set; }
    }
}
