// <copyright file="DataDragonItem.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.DataDragon.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// An item as Data Dragon describes it, trimmed to what PokeLoL needs to tell a finished item and a build archetype.
    /// </summary>
    public class DataDragonItem
    {
        /// <summary>
        /// Gets or sets the item ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the item name, in French.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the total price.
        /// </summary>
        public int Gold { get; set; }

        /// <summary>
        /// Gets or sets Riot's tags (Boots, SpellDamage, CriticalStrike...).
        /// </summary>
        public List<string> Tags { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the stats the archetype classifier reads, by Data Dragon stat name.
        /// </summary>
        public Dictionary<string, double> Stats { get; set; } = new Dictionary<string, double>();

        /// <summary>
        /// Gets or sets how many items this one builds into (0 for a finished item).
        /// </summary>
        public int Into { get; set; }

        /// <summary>
        /// Gets or sets the items this one is built from.
        /// </summary>
        public List<int> From { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the build depth (1 for a basic component).
        /// </summary>
        public int Depth { get; set; } = 1;

        /// <summary>
        /// Gets or sets a value indicating whether the item exists on Summoner's Rift.
        /// </summary>
        public bool OnSummonersRift { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the item can be bought.
        /// </summary>
        public bool Purchasable { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether the item is consumed on use.
        /// </summary>
        public bool Consumed { get; set; }
    }
}
