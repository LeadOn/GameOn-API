// <copyright file="LoLClientHonorDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLClientHonorDto class. The honor the League client shows.
    /// </summary>
    public class LoLClientHonorDto
    {
        /// <summary>
        /// Gets or sets the honor level (0 to 5).
        /// </summary>
        public int Level { get; set; }

        /// <summary>
        /// Gets or sets the checkpoint within the level, null when the client gives none.
        /// </summary>
        public int? Checkpoint { get; set; }
    }
}
