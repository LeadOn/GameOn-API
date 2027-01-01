// <copyright file="PokelolPokedexDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// A player's Pokédex.
    /// </summary>
    public class PokelolPokedexDto
    {
        /// <summary>
        /// Gets or sets whose it is.
        /// </summary>
        public PokelolPlayerRefDto Player { get; set; } = new PokelolPlayerRefDto();

        /// <summary>
        /// Gets or sets the champions they had, over all their runs; the others are the meta's.
        /// </summary>
        public List<PokelolPokedexEntryDto> Champions { get; set; } = new List<PokelolPokedexEntryDto>();
    }
}
