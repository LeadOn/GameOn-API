// <copyright file="PokelolOffer.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// An article of the travelling merchant.
    /// </summary>
    public class PokelolOffer
    {
        /// <summary>
        /// Gets or sets the item.
        /// </summary>
        public string Item { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets its price, in gold.
        /// </summary>
        public int Price { get; set; }

        /// <summary>
        /// Gets or sets the price it has in the shop, when the merchant sells it for less.
        /// </summary>
        public int? FullPrice { get; set; }
    }
}
