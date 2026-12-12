// <copyright file="NuzlolLevelSlotsDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The extra slots a champion's level opens.
    /// </summary>
    public class NuzlolLevelSlotsDto
    {
        /// <summary>
        /// Gets or sets the extra item slots.
        /// </summary>
        public int Items { get; set; }

        /// <summary>
        /// Gets or sets the extra summoner spell slots.
        /// </summary>
        public int Spells { get; set; }
    }
}
