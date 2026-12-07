// <copyright file="OpggItemPick.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// A group of items OP.GG lists together (a core path, a pair of boots, a late item), with its pick rate.
    /// </summary>
    public class OpggItemPick
    {
        /// <summary>
        /// Gets or sets the item IDs, in buying order.
        /// </summary>
        public List<int> Ids { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the share of the position's games that picked it (0-1).
        /// </summary>
        public double PickRate { get; set; }
    }
}
