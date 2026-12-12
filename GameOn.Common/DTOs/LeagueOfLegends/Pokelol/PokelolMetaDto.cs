// <copyright file="PokelolMetaDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The patch data and the rules the PokeLoL front renders.
    /// </summary>
    public class PokelolMetaDto
    {
        /// <summary>
        /// Gets or sets the Data Dragon version.
        /// </summary>
        public string Version { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champions, by name.
        /// </summary>
        public List<PokelolMetaChampionDto> Champions { get; set; } = new List<PokelolMetaChampionDto>();

        /// <summary>
        /// Gets or sets the Summoner's Rift items.
        /// </summary>
        public List<PokelolMetaItemDto> Items { get; set; } = new List<PokelolMetaItemDto>();

        /// <summary>
        /// Gets or sets the rune trees and keystones.
        /// </summary>
        public List<PokelolMetaRuneTreeDto> Runes { get; set; } = new List<PokelolMetaRuneTreeDto>();

        /// <summary>
        /// Gets or sets the default rules.
        /// </summary>
        public PokelolRules DefaultRules { get; set; } = new PokelolRules();

        /// <summary>
        /// Gets or sets the shop.
        /// </summary>
        public List<PokelolShopItem> ShopItems { get; set; } = new List<PokelolShopItem>();

        /// <summary>
        /// Gets or sets what each level unlocks.
        /// </summary>
        public Dictionary<int, string> LevelPerks { get; set; } = new Dictionary<int, string>();

        /// <summary>
        /// Gets or sets the extra item and summoner spell slots each level opens, levels 1 to 10.
        /// </summary>
        public Dictionary<int, PokelolLevelSlotsDto> LevelSlots { get; set; } = new Dictionary<int, PokelolLevelSlotsDto>();

        /// <summary>
        /// Gets or sets the summoner spells a run may allow (its kit's and the extra ones), Flash first.
        /// </summary>
        public List<PokelolMetaSpellDto> SummonerSpells { get; set; } = new List<PokelolMetaSpellDto>();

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
