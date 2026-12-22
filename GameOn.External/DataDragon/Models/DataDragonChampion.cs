// <copyright file="DataDragonChampion.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.DataDragon.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// A champion as Data Dragon describes it, trimmed to what PokeLoL needs.
    /// </summary>
    public class DataDragonChampion
    {
        /// <summary>
        /// Gets or sets the Data Dragon ID (e.g. MissFortune), used in image URLs.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the numeric champion key, as a string (e.g. 21), which match-v5 calls championId.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion name, in French.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion title, in French.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets Riot's classes (Mage, Marksman...), main class first.
        /// </summary>
        public List<string> Tags { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the attack rating (0-10).
        /// </summary>
        public int Attack { get; set; }

        /// <summary>
        /// Gets or sets the magic rating (0-10).
        /// </summary>
        public int Magic { get; set; }

        /// <summary>
        /// Gets or sets the skins, base skin and chromas included.
        /// </summary>
        public List<DataDragonSkin> Skins { get; set; } = new List<DataDragonSkin>();

        /// <summary>
        /// Gets the skins one can wear for their art: neither the base one nor the chromas.
        /// </summary>
        public IEnumerable<DataDragonSkin> RealSkins => this.Skins.Where(s => s.Num > 0 && s.Parent is null);
    }
}
