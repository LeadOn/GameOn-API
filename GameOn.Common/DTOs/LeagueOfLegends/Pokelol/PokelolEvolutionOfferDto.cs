// <copyright file="PokelolEvolutionOfferDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// An evolution a champion may have now, into one of the player's own skins (from rules version 5).
    /// </summary>
    public class PokelolEvolutionOfferDto
    {
        /// <summary>
        /// Gets or sets which one: 1 or 2, the last.
        /// </summary>
        public int Stage { get; set; }

        /// <summary>
        /// Gets or sets the skins one is drawn from, the cheapest first; empty when none is owned. Never
        /// sent: how an evolution draws its skin is a secret kept from the players.
        /// </summary>
        [JsonIgnore]
        public List<PokelolSkinDto> Skins { get; set; } = new List<PokelolSkinDto>();

        /// <summary>
        /// Gets or sets why it cannot happen yet, in French; null when it can.
        /// </summary>
        public string? Problem { get; set; }
    }
}
