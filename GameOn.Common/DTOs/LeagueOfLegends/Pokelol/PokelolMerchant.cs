// <copyright file="PokelolMerchant.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The travelling merchant met on the way.
    /// </summary>
    public class PokelolMerchant
    {
        /// <summary>
        /// Gets or sets when the team met him.
        /// </summary>
        public DateTime On { get; set; }

        /// <summary>
        /// Gets or sets the games that count he stays for.
        /// </summary>
        public int Left { get; set; }

        /// <summary>
        /// Gets or sets his articles: only one may be bought.
        /// </summary>
        public List<PokelolOffer> Offers { get; set; } = new List<PokelolOffer>();
    }
}
