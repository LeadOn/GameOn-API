// <copyright file="PokelolWeightedItem.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    /// <summary>
    /// An item that may complete a build, with how often players build it.
    /// </summary>
    public class PokelolWeightedItem
    {
        /// <summary>
        /// Gets or sets the item ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets its weight in the draw: the share of games that build it (0-1).
        /// </summary>
        public double Weight { get; set; }
    }
}
