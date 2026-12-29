// <copyright file="PokelolShopItem.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// An item of the PokeLoL shop.
    /// </summary>
    public class PokelolShopItem
    {
        /// <summary>
        /// Gets or sets the item ID (revive, treat, obey, teamTicket, reroll, slot, egg_common, egg_rare, egg_legend).
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name, in French.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the default price (a run's rules may change it).
        /// </summary>
        public int Price { get; set; }

        /// <summary>
        /// Gets or sets what it does, in French.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets what it is used on: dead, team, or null when it needs no target.
        /// </summary>
        public string? Target { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether buying it applies it at once (nothing goes to the inventory).
        /// </summary>
        public bool Instant { get; set; }

        /// <summary>
        /// Gets or sets how many can be bought over a run, when limited.
        /// </summary>
        public int? Max { get; set; }

        /// <summary>
        /// Gets or sets the egg rarity it lays, for eggs.
        /// </summary>
        public string? Egg { get; set; }

        /// <summary>
        /// Gets or sets how many of an egg's two parents the player chooses; the others are drawn.
        /// </summary>
        public int ChosenParents { get; set; }

        /// <summary>
        /// Gets or sets the shelf it stands on: care, bond (affinity and rest), capture or team.
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how rare a chest item is (common, rare, epic, legendary); null for an item sold in the shop.
        /// </summary>
        public string? Rarity { get; set; }

        /// <summary>
        /// Gets or sets the version of the rules it came with: a run created before does not sell it.
        /// </summary>
        public int MinVersion { get; set; } = 1;
    }
}
