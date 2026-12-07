// <copyright file="OpggRunePage.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// A rune page: the most picked full page of one keystone family, with the family's pick rate.
    /// </summary>
    public class OpggRunePage
    {
        /// <summary>
        /// Gets or sets the keystone rune.
        /// </summary>
        public int? Keystone { get; set; }

        /// <summary>
        /// Gets or sets the primary rune tree.
        /// </summary>
        public int? PrimaryStyle { get; set; }

        /// <summary>
        /// Gets or sets the secondary rune tree.
        /// </summary>
        public int? SubStyle { get; set; }

        /// <summary>
        /// Gets or sets the runes, keystone first.
        /// </summary>
        public List<int> Perks { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the stat shards.
        /// </summary>
        public List<int> Shards { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the share of the position's games that picked this keystone family (0-1).
        /// </summary>
        public double PickRate { get; set; }
    }
}
