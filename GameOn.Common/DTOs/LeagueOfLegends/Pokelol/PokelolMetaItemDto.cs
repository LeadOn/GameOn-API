// <copyright file="PokelolMetaItemDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// An item as the PokeLoL front needs it.
    /// </summary>
    public class PokelolMetaItemDto
    {
        /// <summary>
        /// Gets or sets the item ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the price.
        /// </summary>
        public int Gold { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the item is a finished item that can be picked as an extra item.
        /// </summary>
        public bool Finished { get; set; }
    }
}
