// <copyright file="PokelolOwnedSkinsRequest.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The skins the player owns, read by the local bridge from the League client.
    /// </summary>
    public class PokelolOwnedSkinsRequest
    {
        /// <summary>
        /// Gets or sets the PUUID the League client is signed in with.
        /// </summary>
        public string? Puuid { get; set; }

        /// <summary>
        /// Gets or sets the Riot ID ("Name#TAG") the League client is signed in with. What identifies the
        /// account: the client's PUUID is not the form GameOn! stores.
        /// </summary>
        public string? RiotId { get; set; }

        /// <summary>
        /// Gets or sets the skins owned: champion key to skin numbers, base skin excluded.
        /// </summary>
        public Dictionary<string, List<int>> Skins { get; set; } = new Dictionary<string, List<int>>();
    }
}
