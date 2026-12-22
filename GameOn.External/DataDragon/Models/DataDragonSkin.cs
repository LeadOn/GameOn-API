// <copyright file="DataDragonSkin.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.DataDragon.Models
{
    /// <summary>
    /// One skin of a champion.
    /// </summary>
    public class DataDragonSkin
    {
        /// <summary>
        /// Gets or sets the skin number (0 is the base skin).
        /// </summary>
        public int Num { get; set; }

        /// <summary>
        /// Gets or sets the skin name, in French.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the skin this one recolours, for a chroma: Data Dragon lists them too, without any art.
        /// </summary>
        public int? Parent { get; set; }
    }
}
