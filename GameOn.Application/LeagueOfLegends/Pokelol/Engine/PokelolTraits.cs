// <copyright file="PokelolTraits.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System.Collections.Generic;

    /// <summary>
    /// What eggs fuse on: each champion's main position (OP.GG) and region (Riot's Universe site), by
    /// numeric champion key. Either may be missing for a champion; a champion without a region is
    /// simply left out of the region side.
    /// </summary>
    public class PokelolTraits
    {
        /// <summary>
        /// Gets or sets the main position by champion key: TOP, JUNGLE, MID, ADC or SUPPORT.
        /// </summary>
        public Dictionary<string, string> Roles { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Gets or sets the region slug by champion key (unaffiliated champions are absent).
        /// </summary>
        public Dictionary<string, string> Regions { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Gets or sets the French region names by region slug.
        /// </summary>
        public Dictionary<string, string> RegionNames { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Gets a champion's main position.
        /// </summary>
        /// <param name="key">Numeric champion key.</param>
        /// <returns>The position, or null.</returns>
        public string? RoleOf(string key) => this.Roles.TryGetValue(key, out var role) ? role : null;

        /// <summary>
        /// Gets a champion's region slug.
        /// </summary>
        /// <param name="key">Numeric champion key.</param>
        /// <returns>The region slug, or null.</returns>
        public string? RegionOf(string key) => this.Regions.TryGetValue(key, out var region) ? region : null;

        /// <summary>
        /// Gets a region's French name.
        /// </summary>
        /// <param name="slug">Region slug.</param>
        /// <returns>The name, or the slug when unknown.</returns>
        public string RegionName(string slug) => this.RegionNames.TryGetValue(slug, out var name) ? name : slug;
    }
}
