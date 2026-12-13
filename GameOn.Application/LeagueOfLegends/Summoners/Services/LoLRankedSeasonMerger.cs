// <copyright file="LoLRankedSeasonMerger.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Services
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Domain;

    /// <summary>
    /// Writes what the League client says of the splits into an account's <see cref="LoLRankedSeason"/> rows: the
    /// running split gets its peak, the previous one its end and its peak. The client is the best source there
    /// is: its reading replaces a row read from it or imported from OP.GG, never one an admin wrote. A value
    /// the client does not give (no rank, a division missing) leaves the stored one as it was, and sending the
    /// same reading twice changes nothing.
    /// </summary>
    public static class LoLRankedSeasonMerger
    {
        /// <summary>
        /// Applies a report to an account's rows.
        /// </summary>
        /// <param name="existing">The account's rows, tracked: the ones the report touches are changed in place.</param>
        /// <param name="playerId">The account.</param>
        /// <param name="report">A report <see cref="LoLClientProfilePolicy"/> accepted.</param>
        /// <param name="knownSeasonIds">The seasons in the catalogue: a row is only written for one of them.</param>
        /// <param name="now">The time of the reading.</param>
        /// <returns>The rows to add, and how many rows changed (added ones included).</returns>
        public static (List<LoLRankedSeason> Added, int Changed) Apply(
            IReadOnlyCollection<LoLRankedSeason> existing,
            int playerId,
            LoLClientProfileReportDto report,
            ISet<int> knownSeasonIds,
            DateTime now)
        {
            var added = new List<LoLRankedSeason>();
            var changed = 0;

            foreach (var queue in report.Queues ?? new List<LoLClientQueueRanksDto>())
            {
                if (report.Season is { } season && knownSeasonIds.Contains(season.Id))
                {
                    var peak = Rank(queue.HighestTier, queue.HighestDivision);
                    if (peak is not null && Write(existing, added, playerId, queue.QueueType, season.Id, null, peak, now))
                    {
                        changed++;
                    }
                }

                if (report.PreviousSeasonId is { } previous && knownSeasonIds.Contains(previous))
                {
                    var end = Rank(queue.PreviousEndTier, queue.PreviousEndDivision);
                    var peak = Rank(queue.PreviousHighestTier, queue.PreviousHighestDivision);
                    if ((end is not null || peak is not null) && Write(existing, added, playerId, queue.QueueType, previous, end, peak, now))
                    {
                        changed++;
                    }
                }
            }

            return (added, changed);
        }

        private static (string Tier, string Division)? Rank(string? rawTier, string? rawDivision)
        {
            var tier = LoLRankOrder.Tier(rawTier);
            if (tier is null)
            {
                return null;
            }

            var division = LoLRankOrder.Division(tier, rawDivision);
            return division is null ? null : (tier, division);
        }

        private static bool Write(
            IReadOnlyCollection<LoLRankedSeason> existing,
            List<LoLRankedSeason> added,
            int playerId,
            string queueType,
            int seasonId,
            (string Tier, string Division)? end,
            (string Tier, string Division)? peak,
            DateTime now)
        {
            var row = existing.FirstOrDefault(x => x.QueueType == queueType && x.SeasonId == seasonId)
                ?? added.FirstOrDefault(x => x.QueueType == queueType && x.SeasonId == seasonId);
            if (row?.Source == LoLRankedSeason.AdminSource)
            {
                return false;
            }

            var isNew = row is null;
            row ??= new LoLRankedSeason { PlayerId = playerId, QueueType = queueType, SeasonId = seasonId, Source = LoLRankedSeason.ClientSource };

            var changed = isNew || row.Source != LoLRankedSeason.ClientSource;
            if (end is { } e && (row.EndTier != e.Tier || row.EndDivision != e.Division))
            {
                // The LP of another source's end do not go with the client's rank: they are dropped.
                row.EndTier = e.Tier;
                row.EndDivision = e.Division;
                row.EndLp = null;
                changed = true;
            }

            if (peak is { } p && (row.HighestTier != p.Tier || row.HighestDivision != p.Division))
            {
                row.HighestTier = p.Tier;
                row.HighestDivision = p.Division;
                row.HighestLp = null;
                changed = true;
            }

            if (!changed)
            {
                return false;
            }

            row.Source = LoLRankedSeason.ClientSource;
            row.ReadOn = now;
            if (isNew)
            {
                added.Add(row);
            }

            return true;
        }
    }
}
