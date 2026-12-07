// <copyright file="PerksDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Models.DTOs
{
    using System.Collections.Generic;
    using Newtonsoft.Json;

    /// <summary>
    /// Runes of a match-v5 participant.
    /// </summary>
    public class PerksDto
    {
        /// <summary>
        /// Gets or sets the stat shards.
        /// </summary>
        [JsonProperty("statPerks")]
        public PerkStatsDto? StatPerks { get; set; }

        /// <summary>
        /// Gets or sets the two rune trees, primary first.
        /// </summary>
        [JsonProperty("styles")]
        public List<PerkStyleDto> Styles { get; set; } = new List<PerkStyleDto>();
    }
}
