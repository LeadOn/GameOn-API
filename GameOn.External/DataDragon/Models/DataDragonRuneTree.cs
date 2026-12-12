// <copyright file="DataDragonRuneTree.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.DataDragon.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// A rune tree and its keystones.
    /// </summary>
    public class DataDragonRuneTree
    {
        /// <summary>
        /// Gets or sets the tree ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the tree name, in French.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the icon path, relative to Data Dragon's img folder.
        /// </summary>
        public string Icon { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the keystones of the tree.
        /// </summary>
        public List<DataDragonRune> Keystones { get; set; } = new List<DataDragonRune>();

        /// <summary>
        /// Gets or sets the tree's other runes, slot by slot.
        /// </summary>
        public List<DataDragonRune> Minors { get; set; } = new List<DataDragonRune>();

        /// <summary>
        /// Gets or sets the ids of the tree's other runes, row by row (three rows): a page takes one per row.
        /// </summary>
        public List<List<int>> Rows { get; set; } = new List<List<int>>();
    }
}
