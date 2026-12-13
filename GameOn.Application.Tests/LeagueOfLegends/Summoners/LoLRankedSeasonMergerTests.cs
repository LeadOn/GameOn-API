// <copyright file="LoLRankedSeasonMergerTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Summoners
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// Tests for <see cref="LoLRankedSeasonMerger"/>.
    /// </summary>
    public class LoLRankedSeasonMergerTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 13, 18, 0, 0, DateTimeKind.Utc);
        private static readonly HashSet<int> Known = new HashSet<int> { 21, 22, 23 };

        /// <summary>
        /// A first report writes the running split's peak and the previous split's end and peak, per queue.
        /// </summary>
        [Fact]
        public void Apply_FirstReportWritesBothSplits()
        {
            var (added, changed) = LoLRankedSeasonMerger.Apply(new List<LoLRankedSeason>(), 7, LoLClientProfileSamples.Report(), Known, Now);

            Assert.Equal(4, changed);
            Assert.Equal(4, added.Count);
            var current = added.Single(x => x.QueueType == "RANKED_SOLO_5x5" && x.SeasonId == 23);
            Assert.Equal(("PLATINUM", "I"), (current.HighestTier, current.HighestDivision));
            Assert.Null(current.EndTier);
            var previous = added.Single(x => x.QueueType == "RANKED_SOLO_5x5" && x.SeasonId == 22);
            Assert.Equal(("GOLD", "III", "GOLD", "II"), (previous.EndTier, previous.EndDivision, previous.HighestTier, previous.HighestDivision));
            Assert.All(added, x => Assert.Equal((7, LoLRankedSeason.ClientSource), (x.PlayerId, x.Source)));
        }

        /// <summary>
        /// The same report sent again changes nothing.
        /// </summary>
        [Fact]
        public void Apply_IsIdempotent()
        {
            var (rows, _) = LoLRankedSeasonMerger.Apply(new List<LoLRankedSeason>(), 7, LoLClientProfileSamples.Report(), Known, Now);
            var (added, changed) = LoLRankedSeasonMerger.Apply(rows, 7, LoLClientProfileSamples.Report(), Known, Now.AddHours(1));

            Assert.Empty(added);
            Assert.Equal(0, changed);
            Assert.All(rows, x => Assert.Equal(Now, x.ReadOn));
        }

        /// <summary>
        /// A reading replaces an OP.GG row (its LP dropped with its rank) but never an admin's.
        /// </summary>
        [Fact]
        public void Apply_ReplacesOpggButNeverAdmin()
        {
            var opgg = new LoLRankedSeason { PlayerId = 7, QueueType = "RANKED_SOLO_5x5", SeasonId = 22, EndTier = "GOLD", EndDivision = "I", EndLp = 40, Source = LoLRankedSeason.OpggSource };
            var admin = new LoLRankedSeason { PlayerId = 7, QueueType = "RANKED_FLEX_SR", SeasonId = 22, EndTier = "SILVER", EndDivision = "I", Source = LoLRankedSeason.AdminSource };

            LoLRankedSeasonMerger.Apply(new List<LoLRankedSeason> { opgg, admin }, 7, LoLClientProfileSamples.Report(), Known, Now);

            Assert.Equal(("GOLD", "III", (int?)null, LoLRankedSeason.ClientSource), (opgg.EndTier, opgg.EndDivision, opgg.EndLp, opgg.Source));
            Assert.Equal(("SILVER", LoLRankedSeason.AdminSource), (admin.EndTier, admin.Source));
        }

        /// <summary>
        /// An account without a rank writes nothing, and a season missing from the catalogue gets no row.
        /// </summary>
        [Fact]
        public void Apply_SkipsUnrankedAndUnknownSeasons()
        {
            var report = LoLClientProfileSamples.Report();
            foreach (var queue in report.Queues)
            {
                queue.HighestTier = "NONE";
                queue.HighestDivision = "NA";
            }

            var (added, _) = LoLRankedSeasonMerger.Apply(new List<LoLRankedSeason>(), 7, report, new HashSet<int> { 23 }, Now);

            Assert.Empty(added);
        }

        /// <summary>
        /// A peak from Master up is stored with league-v4's « I ».
        /// </summary>
        [Fact]
        public void Apply_StoresApexDivisionAsI()
        {
            var report = LoLClientProfileSamples.Report();
            report.Queues[0].HighestTier = "MASTER";
            report.Queues[0].HighestDivision = "NA";

            var (added, _) = LoLRankedSeasonMerger.Apply(new List<LoLRankedSeason>(), 7, report, Known, Now);

            var current = added.Single(x => x.QueueType == "RANKED_SOLO_5x5" && x.SeasonId == 23);
            Assert.Equal(("MASTER", "I"), (current.HighestTier, current.HighestDivision));
        }
    }
}
