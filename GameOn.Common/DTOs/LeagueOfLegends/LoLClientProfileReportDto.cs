// <copyright file="LoLClientProfileReportDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLClientProfileReportDto class. What the desktop app reads in the League client of an account's profile
    /// that Riot's public API does not serve: honor, and the peaks and ends of the splits.
    /// </summary>
    public class LoLClientProfileReportDto
    {
        /// <summary>
        /// Gets or sets the client's PUUID of the account (not GameOn!'s form).
        /// </summary>
        public string? Puuid { get; set; }

        /// <summary>
        /// Gets or sets the Riot ID (« Name#TAG ») of the account, what identifies it.
        /// </summary>
        public string? RiotId { get; set; }

        /// <summary>
        /// Gets or sets the honor, null when the client did not say.
        /// </summary>
        public LoLClientHonorDto? Honor { get; set; }

        /// <summary>
        /// Gets or sets the split that runs now, null when the client did not say.
        /// </summary>
        public LoLClientSeasonDto? Season { get; set; }

        /// <summary>
        /// Gets or sets Riot's season ID of the previous split (the end-of-season view's), null when unknown.
        /// </summary>
        public int? PreviousSeasonId { get; set; }

        /// <summary>
        /// Gets or sets the ranked queues.
        /// </summary>
        public List<LoLClientQueueRanksDto> Queues { get; set; } = new List<LoLClientQueueRanksDto>();
    }
}
