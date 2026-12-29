// <copyright file="LoLSeasonResolverTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Summoners
{
    using GameOn.Application.LeagueOfLegends.Summoners.Queries.GetSummonerRankHistory;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// Tests for <see cref="LoLSeasonResolver"/> and season-aware gap filling in <see cref="GetSummonerRankHistoryQueryHandler"/>.
    /// </summary>
    public class LoLSeasonResolverTests
    {
        private static readonly LoLSeason[] Seasons =
        {
            Season(15, 2024, 1, "S2024 S1", new DateTime(2024, 1, 10, 12, 0, 0, DateTimeKind.Utc), new DateTime(2024, 5, 14, 22, 59, 59, DateTimeKind.Utc)),
            Season(16, 2024, 2, "S2024 S2", new DateTime(2024, 5, 15, 11, 0, 0, DateTimeKind.Utc), new DateTime(2024, 9, 24, 22, 59, 59, DateTimeKind.Utc)),
            Season(22, 2026, 2, "S2026", new DateTime(2026, 4, 29, 11, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 28, 22, 59, 59, DateTimeKind.Utc)),
            Season(23, 2026, 3, "S2026", new DateTime(2026, 7, 29, 11, 0, 0, DateTimeKind.Utc), new DateTime(2027, 1, 6, 23, 59, 0, DateTimeKind.Utc)),
            Season(24, 2027, 1, "S2027", new DateTime(2027, 1, 7, 12, 0, 0, DateTimeKind.Utc), new DateTime(2027, 4, 6, 22, 59, 0, DateTimeKind.Utc)),
            Season(25, 2027, 2, "S2027", new DateTime(2027, 4, 7, 11, 0, 0, DateTimeKind.Utc), new DateTime(2027, 8, 17, 22, 59, 0, DateTimeKind.Utc)),
        };

        /// <summary>
        /// Timestamps inside a split and during the 12-hour off-season gap after it end up on the ending split,
        /// switching to the new split at its StartsOn.
        /// </summary>
        [Fact]
        public void ResolveSeason_HandlesSplitsAndOffSeasonGap()
        {
            Assert.Equal(23, LoLSeasonResolver.ResolveSeason(Seasons, new DateTime(2026, 12, 29, 18, 0, 0, DateTimeKind.Utc))!.Id);
            Assert.Equal(23, LoLSeasonResolver.ResolveSeason(Seasons, new DateTime(2027, 1, 7, 0, 15, 0, DateTimeKind.Utc))!.Id);
            Assert.Equal(23, LoLSeasonResolver.ResolveSeason(Seasons, new DateTime(2027, 1, 7, 11, 59, 59, DateTimeKind.Utc))!.Id);
            Assert.Equal(24, LoLSeasonResolver.ResolveSeason(Seasons, new DateTime(2027, 1, 7, 12, 0, 0, DateTimeKind.Utc))!.Id);
            Assert.Null(LoLSeasonResolver.ResolveSeason(Seasons, new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        }

        /// <summary>
        /// An early Riot reset during the off-season gap stamps the upcoming ranked season as soon as win/loss counters drop.
        /// </summary>
        [Fact]
        public void ResolveForSnapshot_StampsUpcomingSeasonOnEarlyReset()
        {
            var lastS2026 = Snapshot("EMERALD", "II", 54, 120, 110, new DateTime(2027, 1, 6, 22, 0, 0, DateTimeKind.Utc), seasonId: 23);

            // Late snapshot of final S2026 game (counters rose): stays on split 23.
            var lateS2026 = LoLSeasonResolver.ResolveForSnapshot(Seasons, new DateTime(2027, 1, 7, 0, 10, 0, DateTimeKind.Utc), lastS2026, 121, 110);
            Assert.Equal(23, lateS2026!.Id);

            // Riot opened S2027 early at 11:30 UTC and counters reset (1W 0L): stamped on split 24.
            var earlyS2027 = LoLSeasonResolver.ResolveForSnapshot(Seasons, new DateTime(2027, 1, 7, 11, 30, 0, DateTimeKind.Utc), lastS2026, 1, 0);
            Assert.Equal(24, earlyS2027!.Id);
        }

        /// <summary>
        /// Current rank stays visible during the 12-hour off-season gap, resets to null at S2027 StartsOn until
        /// placed, carries across no-reset splits (S2027 S1 -> S2), and resets across split-reset seasons (S2024 S1 -> S2).
        /// </summary>
        [Fact]
        public void LatestInCurrentRankedSeason_ResetsOnlyAtRankedSeasonBoundaries()
        {
            var s2026 = Snapshot("EMERALD", "II", 54, 120, 110, new DateTime(2026, 12, 28, 20, 0, 0, DateTimeKind.Utc), seasonId: 23);

            // During 12h off-season gap before S2027 StartsOn: still shows S2026.
            var duringGap = LoLSeasonResolver.LatestInCurrentRankedSeason(new[] { s2026 }, Seasons, new DateTime(2027, 1, 7, 6, 0, 0, DateTimeKind.Utc));
            Assert.NotNull(duringGap);
            Assert.Equal("EMERALD", duringGap!.Tier);

            // At S2027 StartsOn (not placed yet): unranked (null).
            var afterLaunch = LoLSeasonResolver.LatestInCurrentRankedSeason(new[] { s2026 }, Seasons, new DateTime(2027, 1, 7, 12, 0, 0, DateTimeKind.Utc));
            Assert.Null(afterLaunch);

            // Once placed in S2027 Split 1: visible in Split 1 AND still visible in Split 2 (same RankedSeason "S2027").
            var s2027 = Snapshot("IRON", "IV", 0, 1, 0, new DateTime(2027, 1, 7, 14, 0, 0, DateTimeKind.Utc), seasonId: 24);
            var inSplit1 = LoLSeasonResolver.LatestInCurrentRankedSeason(new[] { s2027, s2026 }, Seasons, new DateTime(2027, 1, 7, 15, 0, 0, DateTimeKind.Utc));
            var inSplit2 = LoLSeasonResolver.LatestInCurrentRankedSeason(new[] { s2027, s2026 }, Seasons, new DateTime(2027, 4, 10, 15, 0, 0, DateTimeKind.Utc));
            Assert.Equal("IRON", inSplit1!.Tier);
            Assert.Equal("IRON", inSplit2!.Tier);

            // In 2024 (per-split resets: S2024 S1 -> S2024 S2): Split 1 rank drops to null once Split 2 starts.
            var s2024S1 = Snapshot("GOLD", "II", 40, 20, 15, new DateTime(2024, 5, 1, 10, 0, 0, DateTimeKind.Utc), seasonId: 15);
            Assert.Null(LoLSeasonResolver.LatestInCurrentRankedSeason(new[] { s2024S1 }, Seasons, new DateTime(2024, 5, 16, 10, 0, 0, DateTimeKind.Utc)));
        }

        /// <summary>
        /// SameRankedSeason allows no-reset split transitions, blocks ranked season resets and blocks counter drops.
        /// </summary>
        [Fact]
        public void SameRankedSeason_DistinguishesNoResetSplitsFromResets()
        {
            var byId = Seasons.ToDictionary(x => x.Id);

            // 2026 Split 2 -> Split 3 (both "S2026", counters rose): same ranked season.
            Assert.True(LoLSeasonResolver.SameRankedSeason(
                byId,
                Seasons,
                (22, new DateTime(2026, 7, 20, 0, 0, 0, DateTimeKind.Utc), 50, 40),
                (23, new DateTime(2026, 8, 5, 0, 0, 0, DateTimeKind.Utc), 55, 42)));

            // 2026 Split 3 -> 2027 Split 1 ("S2026" -> "S2027"): reset.
            Assert.False(LoLSeasonResolver.SameRankedSeason(
                byId,
                Seasons,
                (23, new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc), 100, 90),
                (24, new DateTime(2027, 1, 8, 0, 0, 0, DateTimeKind.Utc), 1, 0)));

            // Defensive counter-drop check even within the same season ID.
            Assert.False(LoLSeasonResolver.SameRankedSeason(
                byId,
                Seasons,
                (23, new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc), 10, 8),
                (23, new DateTime(2027, 1, 7, 0, 0, 0, DateTimeKind.Utc), 1, 0)));
        }

        /// <summary>
        /// FillGaps carries the rank forward inside a season, stops at a ranked season reset, and resumes once placed.
        /// </summary>
        [Fact]
        public void FillGaps_StopsCarryingForwardAcrossSeasonReset()
        {
            var history = new List<LeagueOfLegendsRankHistory>
            {
                Snapshot("EMERALD", "II", 50, 100, 90, new DateTime(2027, 1, 5, 18, 0, 0, DateTimeKind.Utc), seasonId: 23),
                Snapshot("IRON", "IV", 0, 1, 0, new DateTime(2027, 1, 9, 15, 0, 0, DateTimeKind.Utc), seasonId: 24),
            };

            var filled = GetSummonerRankHistoryQueryHandler.FillGaps(
                history,
                Seasons,
                new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2027, 1, 10, 18, 0, 0, DateTimeKind.Utc),
                LoLRankHistoryGranularity.Day);

            // Jan 5 (real S2026), Jan 6 (carried S2026), Jan 7-8 (unranked gap after reset -> omitted), Jan 9 (real S2027), Jan 10 (carried S2027).
            Assert.Equal(
                new[] { 5, 6, 9, 10 },
                filled.Select(x => x.CreatedOn.Day).ToArray());
            Assert.Equal("EMERALD", filled[0].Tier);
            Assert.Equal("EMERALD", filled[1].Tier);
            Assert.Equal("IRON", filled[2].Tier);
            Assert.Equal("IRON", filled[3].Tier);
        }

        /// <summary>
        /// Bucketed rank history filtered to a past season without an explicit days count spans that season's own
        /// dates instead of rolling back from today, and returns null for a future season that has not started yet.
        /// </summary>
        [Fact]
        public void ResolveBucketWindow_UsesSeasonBoundsWhenFilteredWithoutDays()
        {
            var now = new DateTime(2026, 12, 29, 18, 0, 0, DateTimeKind.Utc);

            // Past season S2024 S1 (id 15): full split bounds, not 90 days back from Dec 2026.
            var past = GetSummonerRankHistoryQueryHandler.ResolveBucketWindow(
                LoLRankHistoryGranularity.Week,
                days: null,
                Seasons,
                new HashSet<int> { 15 },
                now);
            Assert.NotNull(past);
            Assert.Equal(new DateTime(2024, 1, 10, 12, 0, 0, DateTimeKind.Utc), past!.Value.Since);
            Assert.Equal(new DateTime(2024, 5, 14, 22, 59, 59, DateTimeKind.Utc), past.Value.Until);

            // Active season S2026 (ids 22, 23): starts at earliest split, capped at now.
            var active = GetSummonerRankHistoryQueryHandler.ResolveBucketWindow(
                LoLRankHistoryGranularity.Day,
                days: null,
                Seasons,
                new HashSet<int> { 22, 23 },
                now);
            Assert.NotNull(active);
            Assert.Equal(new DateTime(2026, 4, 29, 11, 0, 0, DateTimeKind.Utc), active!.Value.Since);
            Assert.Equal(now, active.Value.Until);

            // Future season S2027 (id 24): has not started yet -> null.
            var future = GetSummonerRankHistoryQueryHandler.ResolveBucketWindow(
                LoLRankHistoryGranularity.Day,
                days: null,
                Seasons,
                new HashSet<int> { 24 },
                now);
            Assert.Null(future);
        }

        private static LoLSeason Season(int id, int year, int split, string rankedSeason, DateTime start, DateTime end)
            => new LoLSeason
            {
                Id = id,
                Year = year,
                Split = split,
                RankedSeason = rankedSeason,
                StartsOn = start,
                EndsOn = end,
            };

        private static LeagueOfLegendsRankHistory Snapshot(string tier, string rank, int lp, int wins, int losses, DateTime on, int? seasonId)
            => new LeagueOfLegendsRankHistory
            {
                PlayerId = 1,
                QueueType = LoLRankOrder.SoloQueue,
                Tier = tier,
                Rank = rank,
                LeaguePoints = lp,
                Wins = wins,
                Losses = losses,
                CreatedOn = on,
                SeasonId = seasonId,
            };
    }
}
