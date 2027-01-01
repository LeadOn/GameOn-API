// <copyright file="PokelolHeldItem.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;

    /// <summary>
    /// The item a champion holds.
    /// </summary>
    public class PokelolHeldItem
    {
        /// <summary>
        /// Gets or sets the item.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many games that count the run had when it was given.
        /// </summary>
        public int Since { get; set; }

        /// <summary>
        /// Gets or sets when it was given: it does nothing in a game already going on then.
        /// </summary>
        public DateTime On { get; set; }
    }
}
