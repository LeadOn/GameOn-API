// <copyright file="LoLApexTierDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLApexTierDto class. What one apex tier took on a day.
    /// </summary>
    public class LoLApexTierDto
    {
        /// <summary>
        /// Gets or sets the tier (GRANDMASTER or CHALLENGER).
        /// </summary>
        public string Tier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many players the tier holds.
        /// </summary>
        public int Places { get; set; }

        /// <summary>
        /// Gets or sets the fewest LP among them.
        /// </summary>
        public int MinLp { get; set; }
    }
}
