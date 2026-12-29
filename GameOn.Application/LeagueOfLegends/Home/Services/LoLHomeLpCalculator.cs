// <copyright file="LoLHomeLpCalculator.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Home.Services
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Domain;

    /// <summary>
    /// Computes the home page's weekly LP change, per-player LP totals and daily LP series without ever
    /// subtracting snapshots across a ranked season reset.
    /// </summary>
    public static class LoLHomeLpCalculator
    {
        /// <summary>
        /// Computes the weekly net LP change and per-player totals across both ranked queues.
        /// </summary>
        /// <param name="twoWindowSnapshots">Snapshots from <c>lastWeekStart</c> onward.</param>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="thisWeekStart">Start of the current window (UTC).</param>
        /// <returns>The crew's net LP change and per-player totals.</returns>
        public static (int NetLpChangeThisWeek, Dictionary<int, int> LpChangeByPlayer) ComputeWeekly(
            IReadOnlyList<LoLHomeRankSnapshot> twoWindowSnapshots,
            IReadOnlyList<LoLSeason> seasons,
            DateTime thisWeekStart)
        {
            var seasonById = seasons.ToDictionary(x => x.Id);
            var netLpChangeThisWeek = 0;
            var lpChangeByPlayer = new Dictionary<int, int>();

            foreach (var queueHistory in twoWindowSnapshots.GroupBy(x => new { x.PlayerId, x.QueueType }))
            {
                var thisWeekSnapshots = queueHistory
                    .Where(x => x.CreatedOn >= thisWeekStart)
                    .OrderBy(x => x.CreatedOn)
                    .ToList();

                if (thisWeekSnapshots.Count == 0)
                {
                    continue;
                }

                var latestThisWeek = thisWeekSnapshots[^1];
                var latestLastWeek = queueHistory
                    .Where(x => x.CreatedOn < thisWeekStart)
                    .OrderByDescending(x => x.CreatedOn)
                    .FirstOrDefault();

                LoLHomeRankSnapshot? baseline = null;

                if (latestLastWeek is not null && SameSeason(seasonById, seasons, latestLastWeek, latestThisWeek))
                {
                    baseline = latestLastWeek;
                }
                else
                {
                    // A reset happened between last week and this week (or the new ranked season opened inside this
                    // window): compare against the account's first reading in the new ranked season this week so
                    // post-placement climbs still count without subtracting the old season's rank.
                    var latestRankedSeason = LoLSeasonResolver.RankedSeasonOf(seasonById, seasons, latestThisWeek.SeasonId, latestThisWeek.CreatedOn);
                    var seasonStartedThisWeek = latestRankedSeason is not null
                        && seasons.Where(x => string.Equals(x.RankedSeason, latestRankedSeason, StringComparison.Ordinal))
                            .Select(x => (DateTime?)x.StartsOn)
                            .Min() >= thisWeekStart;

                    if (latestLastWeek is not null || seasonStartedThisWeek)
                    {
                        var firstInNewSeason = thisWeekSnapshots.FirstOrDefault(x => SameSeason(seasonById, seasons, x, latestThisWeek));
                        if (firstInNewSeason is not null && !ReferenceEquals(firstInNewSeason, latestThisWeek))
                        {
                            baseline = firstInNewSeason;
                        }
                    }
                }

                if (baseline is null)
                {
                    continue;
                }

                var thisWeekLp = LoLRankScaleCalculator.NormalizedLp(latestThisWeek.Tier, latestThisWeek.Rank, latestThisWeek.LeaguePoints);
                var baselineLp = LoLRankScaleCalculator.NormalizedLp(baseline.Tier, baseline.Rank, baseline.LeaguePoints);

                if (thisWeekLp is null || baselineLp is null)
                {
                    continue;
                }

                var lpDelta = thisWeekLp.Value - baselineLp.Value;
                netLpChangeThisWeek += lpDelta;
                lpChangeByPlayer[queueHistory.Key.PlayerId] = lpChangeByPlayer.GetValueOrDefault(queueHistory.Key.PlayerId) + lpDelta;
            }

            return (netLpChangeThisWeek, lpChangeByPlayer);
        }

        /// <summary>
        /// Computes the net LP change per calendar day in the players' timezone, resetting the carry-forward baseline
        /// whenever a ranked season boundary or win/loss reset is crossed.
        /// </summary>
        /// <param name="snapshotsThisWeek">Snapshots from <c>thisWeekStart</c> onward.</param>
        /// <param name="snapshotBeforeWeekByQueue">Last snapshot before <c>thisWeekStart</c> per (player, queue).</param>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="toDay">Maps a UTC timestamp to the players' wall-clock day.</param>
        /// <returns>Net LP change per day.</returns>
        public static Dictionary<DateOnly, int> ComputeDaily(
            IReadOnlyList<LoLHomeRankSnapshot> snapshotsThisWeek,
            IReadOnlyDictionary<(int PlayerId, string QueueType), LoLHomeRankSnapshot> snapshotBeforeWeekByQueue,
            IReadOnlyList<LoLSeason> seasons,
            Func<DateTime, DateOnly> toDay)
        {
            var seasonById = seasons.ToDictionary(x => x.Id);
            var netLpChangeByDay = new Dictionary<DateOnly, int>();

            foreach (var queueHistory in snapshotsThisWeek.GroupBy(x => (x.PlayerId, x.QueueType)))
            {
                var previous = snapshotBeforeWeekByQueue.GetValueOrDefault(queueHistory.Key);

                foreach (var dayGroup in queueHistory.GroupBy(x => toDay(x.CreatedOn)).OrderBy(x => x.Key))
                {
                    var orderedDay = dayGroup.OrderBy(x => x.CreatedOn).ToList();
                    var lastOfDay = orderedDay[^1];
                    LoLHomeRankSnapshot? baseline = null;

                    if (previous is not null && SameSeason(seasonById, seasons, previous, lastOfDay))
                    {
                        baseline = previous;
                    }
                    else
                    {
                        // Across a reset (or on a player's very first day in a new season), never subtract against an
                        // older season's rank; if they climbed further after placing that same day, count that climb.
                        var firstSameSeasonToday = orderedDay.FirstOrDefault(x => SameSeason(seasonById, seasons, x, lastOfDay));
                        if (firstSameSeasonToday is not null && !ReferenceEquals(firstSameSeasonToday, lastOfDay))
                        {
                            baseline = firstSameSeasonToday;
                        }
                    }

                    if (baseline is not null)
                    {
                        var before = LoLRankScaleCalculator.NormalizedLp(baseline.Tier, baseline.Rank, baseline.LeaguePoints);
                        var after = LoLRankScaleCalculator.NormalizedLp(lastOfDay.Tier, lastOfDay.Rank, lastOfDay.LeaguePoints);

                        if (before is not null && after is not null)
                        {
                            netLpChangeByDay[dayGroup.Key] = netLpChangeByDay.GetValueOrDefault(dayGroup.Key) + (after.Value - before.Value);
                        }
                    }

                    previous = lastOfDay;
                }
            }

            return netLpChangeByDay;
        }

        private static bool SameSeason(
            IReadOnlyDictionary<int, LoLSeason> seasonById,
            IReadOnlyList<LoLSeason> seasons,
            LoLHomeRankSnapshot before,
            LoLHomeRankSnapshot after)
            => LoLSeasonResolver.SameRankedSeason(
                seasonById,
                seasons,
                (before.SeasonId, before.CreatedOn, before.Wins, before.Losses),
                (after.SeasonId, after.CreatedOn, after.Wins, after.Losses));
    }
}
