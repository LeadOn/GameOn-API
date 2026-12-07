// <copyright file="DataDragonRune.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.DataDragon.Models
{
    /// <summary>
    /// A keystone rune.
    /// </summary>
    public class DataDragonRune
    {
        /// <summary>
        /// Gets or sets the rune ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the rune name, in French.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the icon path, relative to Data Dragon's img folder.
        /// </summary>
        public string Icon { get; set; } = string.Empty;
    }
}
