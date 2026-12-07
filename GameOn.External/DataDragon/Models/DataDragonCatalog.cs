// <copyright file="DataDragonCatalog.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.DataDragon.Models
{
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Champions, items and runes of the current patch, in French.
    /// </summary>
    public class DataDragonCatalog
    {
        private Dictionary<string, DataDragonChampion>? byKey;
        private Dictionary<string, DataDragonChampion>? byId;

        /// <summary>
        /// Gets or sets the patch version.
        /// </summary>
        public string Version { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champions, sorted by name.
        /// </summary>
        public List<DataDragonChampion> Champions { get; set; } = new List<DataDragonChampion>();

        /// <summary>
        /// Gets or sets the items by ID.
        /// </summary>
        public Dictionary<int, DataDragonItem> Items { get; set; } = new Dictionary<int, DataDragonItem>();

        /// <summary>
        /// Gets or sets the rune trees.
        /// </summary>
        public List<DataDragonRuneTree> Runes { get; set; } = new List<DataDragonRuneTree>();

        /// <summary>
        /// Finds a champion by its numeric key.
        /// </summary>
        /// <param name="key">Numeric key, as a string.</param>
        /// <returns>The champion, or null.</returns>
        public DataDragonChampion? ChampionByKey(string? key)
        {
            this.byKey ??= this.Champions.GroupBy(x => x.Key).ToDictionary(x => x.Key, x => x.First());
            return key is not null && this.byKey.TryGetValue(key, out var champion) ? champion : null;
        }

        /// <summary>
        /// Finds a champion by its Data Dragon ID (case-insensitive, as the live client lower-cases some).
        /// </summary>
        /// <param name="id">Data Dragon ID.</param>
        /// <returns>The champion, or null.</returns>
        public DataDragonChampion? ChampionById(string? id)
        {
            this.byId ??= this.Champions.GroupBy(x => x.Id.ToLowerInvariant()).ToDictionary(x => x.Key, x => x.First());
            return id is not null && this.byId.TryGetValue(id.ToLowerInvariant(), out var champion) ? champion : null;
        }

        /// <summary>
        /// Finds an item by ID.
        /// </summary>
        /// <param name="id">Item ID.</param>
        /// <returns>The item, or null.</returns>
        public DataDragonItem? Item(int id) => this.Items.TryGetValue(id, out var item) ? item : null;
    }
}
