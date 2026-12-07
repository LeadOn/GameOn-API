// <copyright file="PokelolSkinDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// A skin the run's player owns.
    /// </summary>
    public class PokelolSkinDto
    {
        /// <summary>
        /// Gets or sets the skin number.
        /// </summary>
        public int Num { get; set; }

        /// <summary>
        /// Gets or sets the skin name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }
}
