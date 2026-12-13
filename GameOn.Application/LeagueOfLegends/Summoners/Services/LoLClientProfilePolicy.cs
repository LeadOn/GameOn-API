// <copyright file="LoLClientProfilePolicy.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Services
{
    using GameOn.Common.DTOs.LeagueOfLegends;

    /// <summary>
    /// Says what is wrong with a client profile report. Every value ends up in a bounded column or a foreign
    /// key: an unknown one is refused here (a 400, final for the desktop app) rather than failing the save (a
    /// 500, which the app would retry for hours).
    /// </summary>
    public static class LoLClientProfilePolicy
    {
        /// <summary>
        /// The highest season ID taken for one (Riot is at 24 in 2027).
        /// </summary>
        public const int MaxSeasonId = 1000;

        /// <summary>
        /// Says what is wrong with a report.
        /// </summary>
        /// <param name="report">The report.</param>
        /// <returns>An English sentence for the caller's logs, or null when the report is readable.</returns>
        public static string? Problem(LoLClientProfileReportDto? report)
        {
            if (report is null)
            {
                return "Missing report.";
            }

            if ((string.IsNullOrWhiteSpace(report.Puuid) && string.IsNullOrWhiteSpace(report.RiotId)) || report.Puuid?.Length > 150 || report.RiotId?.Length > 100)
            {
                return "Missing account.";
            }

            if (report.Honor is { } honor && (honor.Level is < 0 or > 10 || honor.Checkpoint is < -1 or > 10))
            {
                return "Impossible honor.";
            }

            if (report.Season is { } season)
            {
                if (season.Id is < 1 or > MaxSeasonId || season.Split is < 0 or > 10 || season.TotalSplits is < 0 or > 10)
                {
                    return "Unknown season.";
                }

                if (season.EndsOn <= season.StartsOn || season.StartsOn.Year is < 2009 or > 2100 || season.EndsOn.Year > 2101)
                {
                    return "Impossible season dates.";
                }
            }

            if (report.PreviousSeasonId is < 1 or > MaxSeasonId || (report.Season is not null && report.PreviousSeasonId >= report.Season.Id))
            {
                return "Unknown previous season.";
            }

            var queues = report.Queues ?? new List<LoLClientQueueRanksDto>();
            if (queues.Count > LoLRankOrder.RankedQueues.Count || queues.Any(x => x is null || !LoLRankOrder.RankedQueues.Contains(x.QueueType)) || queues.Select(x => x.QueueType).Distinct().Count() != queues.Count)
            {
                return "Unknown ranked queue.";
            }

            foreach (var queue in queues)
            {
                if (!LoLRankOrder.IsReadableTier(queue.HighestTier) || !LoLRankOrder.IsReadableTier(queue.PreviousEndTier) || !LoLRankOrder.IsReadableTier(queue.PreviousHighestTier))
                {
                    return "Unknown tier.";
                }

                if (!LoLRankOrder.IsReadableDivision(queue.HighestDivision) || !LoLRankOrder.IsReadableDivision(queue.PreviousEndDivision) || !LoLRankOrder.IsReadableDivision(queue.PreviousHighestDivision))
                {
                    return "Unknown division.";
                }
            }

            return null;
        }
    }
}
