// <copyright file="LoLClientSeasonDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLClientSeasonDto class. The season (split) the League client says runs now.
    /// </summary>
    public class LoLClientSeasonDto
    {
        /// <summary>
        /// Gets or sets Riot's season ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the split within the year.
        /// </summary>
        public int? Split { get; set; }

        /// <summary>
        /// Gets or sets how many splits the year has.
        /// </summary>
        public int? TotalSplits { get; set; }

        /// <summary>
        /// Gets or sets when it starts (UTC).
        /// </summary>
        public DateTime StartsOn { get; set; }

        /// <summary>
        /// Gets or sets when it ends (UTC).
        /// </summary>
        public DateTime EndsOn { get; set; }
    }
}
