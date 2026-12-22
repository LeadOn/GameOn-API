// <copyright file="CommunityDragonSkinDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.CommunityDragon.Models.DTOs
{
    using Newtonsoft.Json;

    /// <summary>
    /// A skin of the client's catalogue.
    /// </summary>
    public class CommunityDragonSkinDto
    {
        /// <summary>
        /// Gets or sets the skin ID: champion key × 1000 + skin number.
        /// </summary>
        [JsonProperty("id")]
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the rarity (kNoRarity, kEpic, kLegendary, kMythic…).
        /// </summary>
        [JsonProperty("rarity")]
        public string? Rarity { get; set; }
    }
}
