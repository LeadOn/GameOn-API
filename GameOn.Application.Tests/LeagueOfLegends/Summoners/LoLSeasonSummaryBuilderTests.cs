// <copyright file="LoLSeasonSummaryBuilderTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Summoners
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// Tests for <see cref="LoLSeasonSummaryBuilder"/>.
    /// </summary>
    public class LoLSeasonSummaryBuilderTests
    {
        private const string Solo = "RANKED_SOLO_5x5";
        private static readonly DateTime Now = new DateTime(2026, 12, 13, 18, 0, 0, DateTimeKind.Utc);

        private static readonly LoLSeason[] Seasons =
        {
            Season(20, 2025, 3, "S2025", new DateTime(2025, 8, 27), new DateTime(2026, 1, 7, 23, 59, 59)),
            Season(21, 2026, 1, "S2026", new DateTime(2026, 1, 8), new DateTime(2026, 4, 28, 22, 59, 59)),
            Season(22, 2026, 2, "S2026", new DateTime(2026, 4, 29), new DateTime(2026, 7, 28, 22, 59, 59)),
            Season(23, 2026, 3, "S2026", new DateTime(2026, 7, 29), new DateTime(2027, 1, 6, 23, 59, 0)),
        };

        /// <summary>
        /// A ranked season gathers its splits; its peak is the highest of theirs, its lowest the lowest reading.
        /// </summary>
        [Fact]
        public void Build_GathersSplitsIntoTheRankedSeason()
        {
            var rows = new List<LoLRankedSeason>
            {
                Row(22, end: ("GOLD", "III"), peak: ("GOLD", "II")),
                Row(23, end: null, peak: ("PLATINUM", "I")),
            };
            var snapshots = new List<LoLRankSnapshot>
            {
                Snap("SILVER", "I", 50, new DateTime(2026, 2, 1)),
                Snap("GOLD", "IV", 10, new DateTime(2026, 3, 1)),
                Snap("PLATINUM", "II", 84, new DateTime(2026, 12, 1)),
            };

            var result = LoLSeasonSummaryBuilder.Build(Seasons, rows, snapshots, Now);

            var season = Assert.Single(Assert.Single(result.Queues).Seasons);
            Assert.Equal("S2026", season.Name);
            Assert.True(season.Current);
            Assert.Null(season.End);
            Assert.Equal(("PLATINUM", "I", "client"), (season.Peak!.Tier, season.Peak.Division, season.Peak.Source));
            Assert.Equal(("SILVER", "I", 50, "snapshots"), (season.Lowest!.Tier, season.Lowest.Division, season.Lowest.Lp, season.Lowest.Source));
            Assert.Equal(new[] { 23, 22, 21 }, season.Splits.Select(x => x.SeasonId));
            Assert.Equal("2026 · Split 2", season.Splits[1].Name);
            Assert.Equal(("GOLD", "III", "client"), (season.Splits[1].End!.Tier, season.Splits[1].End!.Division, season.Splits[1].End!.Source));
        }

        /// <summary>
        /// A split without a row takes its peak and end from the readings taken within its dates.
        /// </summary>
        [Fact]
        public void Build_FallsBackOnTheReadings()
        {
            var snapshots = new List<LoLRankSnapshot>
            {
                Snap("GOLD", "IV", 10, new DateTime(2026, 2, 1)),
                Snap("GOLD", "II", 60, new DateTime(2026, 3, 1)),
                Snap("GOLD", "III", 20, new DateTime(2026, 4, 20)),
            };

            var result = LoLSeasonSummaryBuilder.Build(Seasons, new List<LoLRankedSeason>(), snapshots, Now);

            var split = Assert.Single(Assert.Single(Assert.Single(result.Queues).Seasons).Splits);
            Assert.Equal(21, split.SeasonId);
            Assert.Equal(("GOLD", "II", 60, "snapshots"), (split.Peak!.Tier, split.Peak.Division, split.Peak.Lp, split.Peak.Source));
            Assert.Equal(("GOLD", "III", 20), (split.End!.Tier, split.End.Division, split.End.Lp));
        }

        /// <summary>
        /// A reading higher than the client's peak wins; at the same rank, the reading brings its LP.
        /// </summary>
        [Fact]
        public void Build_PeakIsTheHigherOfRowAndReadings()
        {
            var rows = new List<LoLRankedSeason> { Row(23, end: null, peak: ("PLATINUM", "II")) };
            var snapshots = new List<LoLRankSnapshot> { Snap("PLATINUM", "II", 84, new DateTime(2026, 12, 1)) };

            var result = LoLSeasonSummaryBuilder.Build(Seasons, rows, snapshots, Now);

            var peak = result.Queues[0].Seasons[0].Splits[0].Peak!;
            Assert.Equal(("PLATINUM", "II", 84, "snapshots"), (peak.Tier, peak.Division, peak.Lp, peak.Source));
        }

        /// <summary>
        /// A past ranked season takes its end from its last split; a queue with nothing known is left out.
        /// </summary>
        [Fact]
        public void Build_PastSeasonEndsWithItsLastSplit()
        {
            var rows = new List<LoLRankedSeason> { Row(20, end: ("EMERALD", "IV"), peak: ("EMERALD", "II")) };

            var result = LoLSeasonSummaryBuilder.Build(Seasons, rows, new List<LoLRankSnapshot>(), Now);

            var queue = Assert.Single(result.Queues);
            Assert.Equal(Solo, queue.QueueType);
            var season = Assert.Single(queue.Seasons);
            Assert.Equal("S2025", season.Name);
            Assert.False(season.Current);
            Assert.Equal(("EMERALD", "IV"), (season.End!.Tier, season.End.Division));
            Assert.Null(season.Lowest);
        }

        /// <summary>
        /// From Master up the division is shown as none.
        /// </summary>
        [Fact]
        public void Build_ShowsNoDivisionFromMasterUp()
        {
            var snapshots = new List<LoLRankSnapshot> { Snap("MASTER", "I", 120, new DateTime(2026, 12, 1)) };

            var result = LoLSeasonSummaryBuilder.Build(Seasons, new List<LoLRankedSeason>(), snapshots, Now);

            Assert.Null(result.Queues[0].Seasons[0].Peak!.Division);
        }

        /// <summary>
        /// Once a no-reset ranked season ends, an account that stopped playing before its last split keeps its
        /// last played split's end as the season end instead of null.
        /// </summary>
        [Fact]
        public void Build_InactiveLastSplitInNoResetYear_FallsBackToLastKnownSplitEnd()
        {
            var rows = new List<LoLRankedSeason>
            {
                Row(22, end: ("GOLD", "III"), peak: ("GOLD", "II")),
            };

            var afterS2026 = new DateTime(2027, 1, 8, 12, 0, 0, DateTimeKind.Utc);
            var result = LoLSeasonSummaryBuilder.Build(Seasons, rows, new List<LoLRankSnapshot>(), afterS2026);

            var season = Assert.Single(Assert.Single(result.Queues).Seasons);
            Assert.Equal("S2026", season.Name);
            Assert.False(season.Current);
            Assert.Equal(("GOLD", "III", "client"), (season.End!.Tier, season.End.Division, season.End.Source));
        }

        /// <summary>
        /// A snapshot taken in the 12-hour off-season gap after Split 23 ended still attaches to Split 23 via SeasonId.
        /// </summary>
        [Fact]
        public void Build_OffSeasonGapSnapshotWithSeasonId_AttachesToEndingSplit()
        {
            var snapshots = new List<LoLRankSnapshot>
            {
                new LoLRankSnapshot(Solo, "PLATINUM", "IV", 75, new DateTime(2027, 1, 7, 0, 10, 0, DateTimeKind.Utc), SeasonId: 23),
            };

            var afterS2026 = new DateTime(2027, 1, 8, 12, 0, 0, DateTimeKind.Utc);
            var result = LoLSeasonSummaryBuilder.Build(Seasons, new List<LoLRankedSeason>(), snapshots, afterS2026);

            var season = Assert.Single(Assert.Single(result.Queues).Seasons);
            Assert.Equal("S2026", season.Name);
            Assert.Equal(("PLATINUM", "IV", 75, "snapshots"), (season.End!.Tier, season.End.Division, season.End.Lp, season.End.Source));
        }

        /// <summary>
        /// JungleDiff snapshots take priority over OP.GG on peak ties, fresher ends, and live W/L counts, while
        /// OP.GG still rescues older seasons where JungleDiff stopped tracking early.
        /// </summary>
        [Fact]
        public void Build_JungleDiffTakesPriorityOverOpggWhenMoreRecentOrComplete()
        {
            var rows = new List<LoLRankedSeason>
            {
                // S2026 Split 3: OP.GG imported earlier with older W/L and tied peak
                new LoLRankedSeason
                {
                    PlayerId = 7,
                    QueueType = Solo,
                    SeasonId = 23,
                    HighestTier = "PLATINUM",
                    HighestDivision = "I",
                    HighestLp = 4,
                    Wins = 248,
                    Losses = 229,
                    Source = LoLRankedSeason.OpggSource,
                    ReadOn = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc),
                },

                // S2025 Split 3: OP.GG has more total games than JungleDiff's partial snapshots, and a stale end
                // superseded by a fresher JungleDiff snapshot
                new LoLRankedSeason
                {
                    PlayerId = 7,
                    QueueType = Solo,
                    SeasonId = 20,
                    EndTier = "GOLD",
                    EndDivision = "II",
                    EndLp = 10,
                    Wins = 120,
                    Losses = 100,
                    Source = LoLRankedSeason.OpggSource,
                    ReadOn = new DateTime(2025, 11, 1, 12, 0, 0, DateTimeKind.Utc),
                },
            };

            var snapshots = new List<LoLRankSnapshot>
            {
                // S2025: JungleDiff has a fresher end snapshot (Dec 2025 > Nov 2025 ReadOn) with fewer total games
                new LoLRankSnapshot(Solo, "GOLD", "I", 55, new DateTime(2025, 12, 30, 12, 0, 0, DateTimeKind.Utc), SeasonId: 20, Wins: 40, Losses: 35),

                // S2026: exact peak tie with OP.GG (Plat I 4 LP) and fresher live W/L (255W / 232L > 248W / 229L)
                new LoLRankSnapshot(Solo, "PLATINUM", "I", 4, new DateTime(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc), SeasonId: 23, Wins: 255, Losses: 232),
            };

            var result = LoLSeasonSummaryBuilder.Build(Seasons, rows, snapshots, Now);
            var soloSeasons = Assert.Single(result.Queues).Seasons;

            var s2026 = soloSeasons.Single(x => x.Name == "S2026");
            Assert.Equal(("PLATINUM", "I", 4, "snapshots"), (s2026.Peak!.Tier, s2026.Peak.Division, s2026.Peak.Lp, s2026.Peak.Source));
            Assert.Equal((255, 232), (s2026.Wins, s2026.Losses));
            Assert.Equal((255, 232), (s2026.Splits[0].Wins, s2026.Splits[0].Losses));

            var s2025 = soloSeasons.Single(x => x.Name == "S2025");
            Assert.Equal(("GOLD", "I", 55, "snapshots"), (s2025.End!.Tier, s2025.End.Division, s2025.End.Lp, s2025.End.Source));
            Assert.Equal((120, 100), (s2025.Wins, s2025.Losses));
        }

        /// <summary>
        /// JungleDiff's exact per-queue main champion replaces OP.GG's mixed Solo+Flex main once JungleDiff tracks
        /// the season (at least 90% of its ranked games or more games on the main champion), while keeping OP.GG
        /// when JungleDiff only holds a small slice of the season.
        /// </summary>
        [Fact]
        public void Build_PrefersJungleDiffPerQueueMainChampionWhenCompleteElseFallsBackToOpgg()
        {
            var rows = new List<LoLRankedSeason>
            {
                new LoLRankedSeason
                {
                    PlayerId = 7,
                    QueueType = Solo,
                    SeasonId = 23,
                    HighestTier = "PLATINUM",
                    HighestDivision = "I",
                    Wins = 10,
                    Losses = 10,
                    MainChampionId = 142,
                    MainChampionName = "Zoe",
                    MainChampionGames = 15, // inflated by Flex games on OP.GG
                    MainChampionWins = 8,
                    Source = LoLRankedSeason.OpggSource,
                },
                new LoLRankedSeason
                {
                    PlayerId = 7,
                    QueueType = Solo,
                    SeasonId = 20,
                    EndTier = "GOLD",
                    EndDivision = "I",
                    Wins = 100,
                    Losses = 100,
                    MainChampionId = 103,
                    MainChampionName = "Ahri",
                    MainChampionGames = 80,
                    MainChampionWins = 45,
                    Source = LoLRankedSeason.OpggSource,
                },
            };

            // 19 of 20 SoloQ games in S2026 tracked in JungleDiff (95% coverage): Lux (12 games) beats OP.GG's mixed Zoe (15).
            var games = new List<LoLRankedGameEntry>();
            for (var i = 0; i < 12; i++)
            {
                games.Add(new LoLRankedGameEntry(Solo, 99, "Lux", i < 7, new DateTime(2026, 9, 1 + i, 18, 0, 0, DateTimeKind.Utc)));
            }

            for (var i = 0; i < 7; i++)
            {
                games.Add(new LoLRankedGameEntry(Solo, 142, "Zoe", i < 3, new DateTime(2026, 10, 1 + i, 18, 0, 0, DateTimeKind.Utc)));
            }

            // Only 5 of 200 SoloQ games tracked in S2025 (2.5% coverage): OP.GG's Ahri (80 games) is preserved.
            for (var i = 0; i < 5; i++)
            {
                games.Add(new LoLRankedGameEntry(Solo, 64, "LeeSin", true, new DateTime(2025, 10, 1 + i, 18, 0, 0, DateTimeKind.Utc)));
            }

            var result = LoLSeasonSummaryBuilder.Build(Seasons, rows, new List<LoLRankSnapshot>(), Now, games);
            var soloSeasons = Assert.Single(result.Queues).Seasons;

            var s2026 = soloSeasons.Single(x => x.Name == "S2026");
            Assert.Equal(("Lux", 12, 7), (s2026.MainChampionName, s2026.MainChampionGames, s2026.MainChampionWins));

            var s2025 = soloSeasons.Single(x => x.Name == "S2025");
            Assert.Equal(("Ahri", 80, 45), (s2025.MainChampionName, s2025.MainChampionGames, s2025.MainChampionWins));
        }

        private static LoLSeason Season(int id, int year, int split, string rankedSeason, DateTime start, DateTime end)
            => new LoLSeason
            {
                Id = id,
                Year = year,
                Split = split,
                RankedSeason = rankedSeason,
                StartsOn = DateTime.SpecifyKind(start, DateTimeKind.Utc),
                EndsOn = DateTime.SpecifyKind(end, DateTimeKind.Utc),
            };

        private static LoLRankedSeason Row(int seasonId, (string Tier, string Division)? end, (string Tier, string Division)? peak)
            => new LoLRankedSeason
            {
                PlayerId = 7,
                QueueType = Solo,
                SeasonId = seasonId,
                EndTier = end?.Tier,
                EndDivision = end?.Division,
                HighestTier = peak?.Tier,
                HighestDivision = peak?.Division,
                Source = LoLRankedSeason.ClientSource,
            };

        private static LoLRankSnapshot Snap(string tier, string rank, int lp, DateTime on)
            => new LoLRankSnapshot(Solo, tier, rank, lp, DateTime.SpecifyKind(on, DateTimeKind.Utc));
    }
}
