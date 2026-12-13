// <copyright file="LoLClientProfileSamples.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Summoners
{
    using GameOn.Common.DTOs.LeagueOfLegends;

    /// <summary>
    /// Client profile reports shaped like the ones the League client gave on 2026-12-13 (an anonymous account).
    /// </summary>
    internal static class LoLClientProfileSamples
    {
        /// <summary>
        /// Split 3 of 2026 running, split 2 over: Platinum I at best in Solo/Duo, Gold IV at the end of Flex.
        /// </summary>
        /// <returns>A new report.</returns>
        public static LoLClientProfileReportDto Report() => new LoLClientProfileReportDto
        {
            Puuid = "00000000-0000-0000-0000-000000000000",
            RiotId = "Someone#EUW",
            Honor = new LoLClientHonorDto { Level = 4, Checkpoint = -1 },
            Season = new LoLClientSeasonDto
            {
                Id = 23,
                Split = 3,
                TotalSplits = 3,
                StartsOn = new DateTime(2026, 7, 29, 11, 0, 0, DateTimeKind.Utc),
                EndsOn = new DateTime(2027, 1, 6, 23, 59, 0, DateTimeKind.Utc),
            },
            PreviousSeasonId = 22,
            Queues = new List<LoLClientQueueRanksDto>
            {
                new LoLClientQueueRanksDto
                {
                    QueueType = "RANKED_SOLO_5x5",
                    HighestTier = "PLATINUM",
                    HighestDivision = "I",
                    PreviousEndTier = "GOLD",
                    PreviousEndDivision = "III",
                    PreviousHighestTier = "GOLD",
                    PreviousHighestDivision = "II",
                },
                new LoLClientQueueRanksDto
                {
                    QueueType = "RANKED_FLEX_SR",
                    HighestTier = "GOLD",
                    HighestDivision = "III",
                    PreviousEndTier = "GOLD",
                    PreviousEndDivision = "IV",
                    PreviousHighestTier = "GOLD",
                    PreviousHighestDivision = "IV",
                },
            },
        };
    }
}
