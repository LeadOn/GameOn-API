// <copyright file="NuzlolMetaDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The patch data and the rules the NuzLoL front renders.
    /// </summary>
    public class NuzlolMetaDto
    {
        /// <summary>
        /// Gets or sets the Data Dragon version.
        /// </summary>
        public string Version { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champions, by name.
        /// </summary>
        public List<NuzlolMetaChampionDto> Champions { get; set; } = new List<NuzlolMetaChampionDto>();

        /// <summary>
        /// Gets or sets the Summoner's Rift items.
        /// </summary>
        public List<NuzlolMetaItemDto> Items { get; set; } = new List<NuzlolMetaItemDto>();

        /// <summary>
        /// Gets or sets the rune trees and keystones.
        /// </summary>
        public List<NuzlolMetaRuneTreeDto> Runes { get; set; } = new List<NuzlolMetaRuneTreeDto>();

        /// <summary>
        /// Gets or sets the default rules.
        /// </summary>
        public NuzlolRules DefaultRules { get; set; } = new NuzlolRules();

        /// <summary>
        /// Gets or sets the shop.
        /// </summary>
        public List<NuzlolShopItem> ShopItems { get; set; } = new List<NuzlolShopItem>();

        /// <summary>
        /// Gets or sets what each level unlocks.
        /// </summary>
        public Dictionary<int, string> LevelPerks { get; set; } = new Dictionary<int, string>();

        /// <summary>
        /// Gets or sets the extra item and summoner spell slots each level opens, levels 1 to 10.
        /// </summary>
        public Dictionary<int, NuzlolLevelSlotsDto> LevelSlots { get; set; } = new Dictionary<int, NuzlolLevelSlotsDto>();

        /// <summary>
        /// Gets or sets the summoner spells a run may allow (its kit's and the extra ones), Flash first.
        /// </summary>
        public List<NuzlolMetaSpellDto> SummonerSpells { get; set; } = new List<NuzlolMetaSpellDto>();

        /// <summary>
        /// Gets or sets the stat shards a page may take, row by row (offence, flex, defence).
        /// </summary>
        public List<List<int>> ShardRows { get; set; } = new List<List<int>>();

        /// <summary>
        /// Gets or sets the build archetypes.
        /// </summary>
        public List<string> Archetypes { get; set; } = new List<string>();
    }
}
