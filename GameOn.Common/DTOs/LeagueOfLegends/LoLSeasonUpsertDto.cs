// <copyright file="LoLSeasonUpsertDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLSeasonUpsertDto class. An admin's creation or update of a split in the <c>LoLSeason</c> catalogue.
    /// </summary>
    public class LoLSeasonUpsertDto
    {
        /// <summary>
        /// Gets or sets when the split starts (UTC).
        /// </summary>
        public DateTime StartsOn { get; set; }

        /// <summary>
        /// Gets or sets when the split ends (UTC).
        /// </summary>
        public DateTime EndsOn { get; set; }

        /// <summary>
        /// Gets or sets the calendar year the split belongs to.
        /// </summary>
        public int Year { get; set; }

        /// <summary>
        /// Gets or sets the split number within the year, or null for one-season years.
        /// </summary>
        public int? Split { get; set; }

        /// <summary>
        /// Gets or sets the ranked season name grouping splits between two rank resets (e.g. « S2027 » or « S2027 S2 »).
        /// </summary>
        public string RankedSeason { get; set; } = string.Empty;
    }
}
