// <copyright file="PokelolRunePage.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A rune page: keystone, trees, runes and shards.
    /// </summary>
    public class PokelolRunePage
    {
        /// <summary>
        /// Gets or sets the keystone rune.
        /// </summary>
        public int? Keystone { get; set; }

        /// <summary>
        /// Gets or sets the primary tree.
        /// </summary>
        public int? Primary { get; set; }

        /// <summary>
        /// Gets or sets the secondary tree.
        /// </summary>
        public int? Sub { get; set; }

        /// <summary>
        /// Gets or sets every rune picked, keystone first.
        /// </summary>
        public List<int> Perks { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the stat shards.
        /// </summary>
        public List<int> Shards { get; set; } = new List<int>();
    }
}
