// <copyright file="OpggChampionBuild.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// The most played build of a champion at one position on the current patch, as OP.GG publishes it.
    /// </summary>
    public class OpggChampionBuild
    {
        /// <summary>
        /// Gets or sets the position the build was read for.
        /// </summary>
        public string Position { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets every item of the build in OP.GG's order: core items, boots, then the late items.
        /// Components may appear; the caller keeps the finished ones.
        /// </summary>
        public List<int> Items { get; set; } = new List<int>();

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
    }
}
