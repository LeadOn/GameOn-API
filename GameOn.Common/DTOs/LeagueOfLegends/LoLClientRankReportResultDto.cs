// <copyright file="LoLClientRankReportResultDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLClientRankReportResultDto class. What became of a League client's rank reading.
    /// </summary>
    public class LoLClientRankReportResultDto
    {
        /// <summary>
        /// Gets or sets the outcome: "applied" (the game is stored and now carries this change),
        /// "pending" (stored, waiting for the game to be imported) or "incoherent" (stored, but it does not
        /// match the game's result, so the snapshots keep deciding).
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the LP change the game now carries, when it is stored and has one.
        /// </summary>
        public int? LeaguePointsChange { get; set; }
    }
}
