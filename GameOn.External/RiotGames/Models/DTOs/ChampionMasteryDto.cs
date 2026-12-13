// <copyright file="ChampionMasteryDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Models.DTOs
{
    using Newtonsoft.Json;

    /// <summary>
    /// One champion's mastery, as champion-mastery-v4 serves it.
    /// </summary>
    public class ChampionMasteryDto
    {
        /// <summary>
        /// Gets or sets the champion ID (Data Dragon's key, e.g. 103).
        /// </summary>
        [JsonProperty("championId")]
        public int ChampionId { get; set; }

        /// <summary>
        /// Gets or sets the mastery level.
        /// </summary>
        [JsonProperty("championLevel")]
        public int ChampionLevel { get; set; }

        /// <summary>
        /// Gets or sets the mastery points.
        /// </summary>
        [JsonProperty("championPoints")]
        public int ChampionPoints { get; set; }

        /// <summary>
        /// Gets or sets the last time the champion was played, in milliseconds since the epoch.
        /// </summary>
        [JsonProperty("lastPlayTime")]
        public long LastPlayTime { get; set; }

        /// <summary>
        /// Gets or sets the season milestone reached on the champion.
        /// </summary>
        [JsonProperty("championSeasonMilestone")]
        public int ChampionSeasonMilestone { get; set; }

        /// <summary>
        /// Gets or sets the marks of mastery the next level requires.
        /// </summary>
        [JsonProperty("markRequiredForNextLevel")]
        public int MarkRequiredForNextLevel { get; set; }

        /// <summary>
        /// Gets or sets the marks of mastery earned towards the next level.
        /// </summary>
        [JsonProperty("tokensEarned")]
        public int TokensEarned { get; set; }
    }
}
