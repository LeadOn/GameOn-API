// <copyright file="PokelolHeldItem.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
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
    }
}
