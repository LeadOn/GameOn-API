// <copyright file="PokelolSkinValues.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System.Collections.Generic;
    using System.Linq;
    using GameOn.External.DataDragon.Models;

    /// <summary>
    /// What the skins are worth, in RP, to tell the cheap ones from the dear ones: Data Dragon gives no price. A skin
    /// sold is worth its shop price; one that is not (mythic shop, Sanctum, rewards) what its rarity stands for.
    /// </summary>
    public class PokelolSkinValues
    {
        // A skin nobody knows yet: a plain one of today.
        private const int Unknown = 975;

        /// <summary>
        /// Gets or sets the value by skin ID (champion key × 1000 + skin number).
        /// </summary>
        public Dictionary<int, int> Values { get; set; } = new Dictionary<int, int>();

        /// <summary>
        /// What a rarity of the League client is worth.
        /// </summary>
        /// <param name="rarity">kNoRarity, kRare, kEpic, kLegendary, kMythic, kUltimate, kExalted or kTranscendent.</param>
        /// <returns>The value, in RP.</returns>
        public static int OfRarity(string? rarity) => rarity switch
        {
            "kRare" => 1200,
            "kEpic" => 1350,
            "kLegendary" => 1820,
            "kMythic" => 2600,
            "kUltimate" => 3250,
            "kExalted" => 5000,
            "kTranscendent" => 10000,
            _ => Unknown,
        };

        /// <summary>
        /// The ID of a champion's skin, as Riot numbers them.
        /// </summary>
        /// <param name="championKey">Champion key.</param>
        /// <param name="num">Skin number.</param>
        /// <returns>The ID, 0 for a key that is not a number.</returns>
        public static int IdOf(string championKey, int num) => int.TryParse(championKey, out var key) ? (key * 1000) + num : 0;

        /// <summary>
        /// A champion's skins but the base one and the chromas, the cheapest first; at the same price, the oldest first (Riot numbers them
        /// as they come out).
        /// </summary>
        /// <param name="champion">Champion.</param>
        /// <returns>The skins.</returns>
        public List<DataDragonSkin> Sorted(DataDragonChampion champion)
            => champion.RealSkins
                .OrderBy(s => this.Values.TryGetValue(IdOf(champion.Key, s.Num), out var value) ? value : Unknown)
                .ThenBy(s => s.Num)
                .ToList();
    }
}
