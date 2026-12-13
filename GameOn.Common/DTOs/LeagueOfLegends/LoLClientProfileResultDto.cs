// <copyright file="LoLClientProfileResultDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLClientProfileResultDto class. What a client profile report changed.
    /// </summary>
    public class LoLClientProfileResultDto
    {
        /// <summary>
        /// Gets or sets the account the report was recorded for.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets how many season rows it wrote.
        /// </summary>
        public int SeasonsWritten { get; set; }
    }
}
