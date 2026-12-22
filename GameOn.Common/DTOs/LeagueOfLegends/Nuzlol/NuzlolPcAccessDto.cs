// <copyright file="NuzlolPcAccessDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    /// <summary>
    /// When the next access to the PC comes, in games that count.
    /// </summary>
    public class NuzlolPcAccessDto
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
