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
        /// The Data Dragon ID inside the live client's raw champion name (`Character_Aatrox_Name`,
        /// `game_character_displayname_Aatrox`), or the value itself when it is already an ID.
        /// </summary>
        /// <param name="id">Raw name or ID.</param>
        /// <returns>The bare ID, or null.</returns>
        public static string? BareChampionId(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            var bare = id.Trim();
            const string displayName = "game_character_displayname_";
            if (bare.StartsWith(displayName, StringComparison.OrdinalIgnoreCase))
            {
                bare = bare[displayName.Length..];
            }
            else if (bare.StartsWith("Character_", StringComparison.OrdinalIgnoreCase) && bare.EndsWith("_Name", StringComparison.OrdinalIgnoreCase) && bare.Length > "Character__Name".Length)
            {
                bare = bare["Character_".Length..^"_Name".Length];
            }

            return bare;
        }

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
        /// Finds a champion by its Data Dragon ID (case-insensitive, as the live client lower-cases some). The game's
        /// Live Client Data names a champion as `game_character_displayname_Aatrox` in older patches and as
        /// `Character_Aatrox_Name` since late 2026; desktop apps up to 1.2.0 send that raw name, so both forms are
        /// read as the ID they wrap.
        /// </summary>
        /// <param name="id">Data Dragon ID, or the live client's raw champion name.</param>
        /// <returns>The champion, or null.</returns>
        public DataDragonChampion? ChampionById(string? id)
        {
            this.byId ??= this.Champions.GroupBy(x => x.Id.ToLowerInvariant()).ToDictionary(x => x.Key, x => x.First());
            var bare = BareChampionId(id);
            return bare is not null && this.byId.TryGetValue(bare.ToLowerInvariant(), out var champion) ? champion : null;
        }

        /// <summary>
        /// Finds an item by ID.
        /// </summary>
        /// <param name="id">Item ID.</param>
        /// <returns>The item, or null.</returns>
        public DataDragonItem? Item(int id) => this.Items.TryGetValue(id, out var item) ? item : null;
    }
}
