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
