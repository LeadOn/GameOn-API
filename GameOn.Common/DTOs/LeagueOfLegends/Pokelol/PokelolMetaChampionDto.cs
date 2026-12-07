// <copyright file="PokelolMetaChampionDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A champion as the PokeLoL front needs it.
    /// </summary>
    public class PokelolMetaChampionDto
    {
        /// <summary>
        /// Gets or sets the Data Dragon ID.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the numeric key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion's main position on OP.GG (TOP, JUNGLE, MID, ADC, SUPPORT), when known.
        /// </summary>
        public string? Role { get; set; }

        /// <summary>
        /// Gets or sets the champion's region slug on Riot's Universe site, when it has one.
        /// </summary>
        public string? Region { get; set; }

        /// <summary>
        /// Gets or sets the region's French name.
        /// </summary>
        public string? RegionName { get; set; }
    }
}
