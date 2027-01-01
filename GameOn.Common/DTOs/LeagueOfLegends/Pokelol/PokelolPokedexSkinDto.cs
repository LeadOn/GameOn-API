// <copyright file="PokelolPokedexSkinDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// A skin a champion was seen in.
    /// </summary>
    public class PokelolPokedexSkinDto
    {
        /// <summary>
        /// Gets or sets the skin number.
        /// </summary>
        public int Num { get; set; }

        /// <summary>
        /// Gets or sets the skin name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether it was worn by a shiny.
        /// </summary>
        public bool Shiny { get; set; }
    }
}
