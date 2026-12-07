// <copyright file="PerkStyleSelectionDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Models.DTOs
{
    using Newtonsoft.Json;

    /// <summary>
    /// One rune picked in a tree.
    /// </summary>
    public class PerkStyleSelectionDto
    {
        /// <summary>
        /// Gets or sets the rune ID.
        /// </summary>
        [JsonProperty("perk")]
        public int Perk { get; set; }
    }
}
