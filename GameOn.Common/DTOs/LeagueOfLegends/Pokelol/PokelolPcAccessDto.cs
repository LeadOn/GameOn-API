// <copyright file="PokelolPcAccessDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// When the next access to the PC comes, in games that count.
    /// </summary>
    public class PokelolPcAccessDto
    {
        /// <summary>
        /// Gets or sets the games left at the earliest.
        /// </summary>
        public int From { get; set; }

        /// <summary>
        /// Gets or sets the games left at the latest.
        /// </summary>
        public int To { get; set; }
    }
}
