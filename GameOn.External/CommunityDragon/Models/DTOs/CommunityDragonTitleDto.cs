// <copyright file="CommunityDragonTitleDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.CommunityDragon.Models.DTOs
{
    using Newtonsoft.Json;

    /// <summary>
    /// A title a player can wear, as Community Dragon's challenges.json lists it.
    /// </summary>
    public class CommunityDragonTitleDto
    {
        /// <summary>
        /// Gets or sets the title's name, in the file's language.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets the item ID, the one challenges-v1 gives as a player's title.
        /// </summary>
        [JsonProperty("itemId")]
        public long ItemId { get; set; }
    }
}
