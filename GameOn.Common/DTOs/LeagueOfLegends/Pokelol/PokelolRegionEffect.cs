// <copyright file="PokelolRegionEffect.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// What the weather does to the champions of a region (from rules version 6).
    /// </summary>
    public class PokelolRegionEffect
    {
        /// <summary>
        /// Gets or sets the effect, as the engine knows it.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the region likes this weather; it fears it otherwise.
        /// </summary>
        public bool Liked { get; set; }

        /// <summary>
        /// Gets or sets its name, in French.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets what it does, in French.
        /// </summary>
        public string Text { get; set; } = string.Empty;
    }
}
