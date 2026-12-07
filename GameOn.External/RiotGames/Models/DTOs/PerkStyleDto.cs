// <copyright file="PerkStyleDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Models.DTOs
{
    using System.Collections.Generic;
    using Newtonsoft.Json;

    /// <summary>
    /// One rune tree of a match-v5 participant.
    /// </summary>
    public class PerkStyleDto
    {
        /// <summary>
        /// Gets or sets the tree's role: primaryStyle or subStyle.
        /// </summary>
        [JsonProperty("description")]
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the runes picked in the tree, keystone first for the primary one.
        /// </summary>
        [JsonProperty("selections")]
        public List<PerkStyleSelectionDto> Selections { get; set; } = new List<PerkStyleSelectionDto>();

        /// <summary>
        /// Gets or sets the tree ID.
        /// </summary>
        [JsonProperty("style")]
        public int Style { get; set; }
    }
}
