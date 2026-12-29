// <copyright file="LoLOpggSeasonMapperTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Ranked
{
    using GameOn.Application.LeagueOfLegends.Ranked.Services;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Domain;
    using GameOn.External.OpGg.Models;
    using Xunit;

    /// <summary>
    /// Tests for <see cref="LoLOpggSeasonMapper"/>.
    /// </summary>
    public class LoLOpggSeasonMapperTests
    {
        private static readonly DateTime NowUtc = new DateTime(2026, 12, 29, 18, 0, 0, DateTimeKind.Utc);

        private static readonly LoLSeason[] Seasons =
        {
            Season(3, 2013, 1, "S3", new DateTime(2013, 2, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2013, 11, 11, 23, 59, 59, DateTimeKind.Utc)),
            Season(7, 2017, 1, "S7", new DateTime(2016, 12, 8, 0, 0, 0, DateTimeKind.Utc), new DateTime(2017, 11, 7, 23, 59, 59, DateTimeKind.Utc)),
            Season(18, 2025, 1, "S2025", new DateTime(2025, 1, 9, 12, 0, 0, DateTimeKind.Utc), new DateTime(2025, 4, 29, 22, 59, 59, DateTimeKind.Utc)),
            Season(19, 2025, 2, "S2025", new DateTime(2025, 4, 30, 11, 0, 0, DateTimeKind.Utc), new DateTime(2025, 8, 26, 22, 59, 59, DateTimeKind.Utc)),
            Season(20, 2025, 3, "S2025", new DateTime(2025, 8, 27, 11, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 7, 23, 59, 59, DateTimeKind.Utc)),
            Season(21, 2026, 1, "S2026", new DateTime(2026, 1, 8, 12, 0, 0, DateTimeKind.Utc), new DateTime(2026, 4, 28, 22, 59, 59, DateTimeKind.Utc)),
            Season(22, 2026, 2, "S2026", new DateTime(2026, 4, 29, 11, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 28, 22, 59, 59, DateTimeKind.Utc)),
            Season(23, 2026, 3, "S2026", new DateTime(2026, 7, 29, 11, 0, 0, DateTimeKind.Utc), new DateTime(2027, 1, 6, 23, 59, 0, DateTimeKind.Utc)),
            Season(24, 2027, 1, "S2027", new DateTime(2027, 1, 7, 12, 0, 0, DateTimeKind.Utc), new DateTime(2027, 4, 6, 22, 59, 0, DateTimeKind.Utc)),
        };

        /// <summary>
        /// Maps legacy divisions (null in S3, V in S7, I from Master up) and routes multi-split peaks to the split
        /// matching their UTC timestamp while leaving the season end on the last split.
        /// </summary>
        [Fact]
        public void Apply_MapsLegacyDivisionsSplitPeaksAndFutureSeasons()
        {
            var profile = new OpggSummonerProfile
            {
                CurrentOpggSeasonId = 33,
                Seasons = new List<OpggSeasonTierEntry>
                {
                    // Legacy S3 without division
                    new OpggSeasonTierEntry
                    {
                        OpggSeasonId = 3,
                        GameType = "SOLORANKED",
                        EndRank = new OpggRankInfo { Tier = "GOLD", Division = null, Lp = 0 },
                    },

                    // Legacy S7 with division 5 ("V")
                    new OpggSeasonTierEntry
                    {
                        OpggSeasonId = 7,
                        GameType = "SOLORANKED",
                        EndRank = new OpggRankInfo { Tier = "PLATINUM", Division = 5, Lp = 12 },
                    },

                    // S2025: ended Emerald II in Split 3 (20), peaked Master in Split 1 (18)
                    new OpggSeasonTierEntry
                    {
                        OpggSeasonId = 31,
                        GameType = "SOLORANKED",
                        EndRank = new OpggRankInfo
                        {
                            Tier = "EMERALD",
                            Division = 2,
                            Lp = 45,
                            Wins = 110,
                            Losses = 98,
                            RecordedAtUtc = new DateTime(2026, 1, 7, 23, 50, 0, DateTimeKind.Utc),
                        },
                        PeakRank = new OpggRankInfo
                        {
                            Tier = "MASTER",
                            Division = 1,
                            Lp = 120,
                            RecordedAtUtc = new DateTime(2025, 3, 15, 9, 0, 0, DateTimeKind.Utc),
                        },
                    },

                    // Future unknown OP.GG season ID (35) resolved by UTC timestamp -> S2027 Split 1 (24)
                    new OpggSeasonTierEntry
                    {
                        OpggSeasonId = 35,
                        GameType = "SOLORANKED",
                        IsCurrentSeason = true,
                        PeakRank = new OpggRankInfo
                        {
                            Tier = "DIAMOND",
                            Division = 4,
                            Lp = 50,
                            RecordedAtUtc = new DateTime(2027, 2, 10, 12, 0, 0, DateTimeKind.Utc),
                        },
                    },
                },
            };

            var (added, changed) = LoLOpggSeasonMapper.Apply(
                Array.Empty<LoLRankedSeason>(),
                playerId: 7,
                profile,
                Seasons,
                new HashSet<(string, int)>(),
                overwriteSnapshots: false,
                NowUtc);

            Assert.Equal(5, changed);
            Assert.Equal(5, added.Count);

            var s3 = Assert.Single(added, x => x.SeasonId == 3);
            Assert.Equal("GOLD", s3.EndTier);
            Assert.Null(s3.EndDivision);
            Assert.Equal(LoLRankedSeason.OpggSource, s3.Source);

            var s7 = Assert.Single(added, x => x.SeasonId == 7);
            Assert.Equal("PLATINUM", s7.EndTier);
            Assert.Equal("V", s7.EndDivision);

            var s2025End = Assert.Single(added, x => x.SeasonId == 20);
            Assert.Equal("EMERALD", s2025End.EndTier);
            Assert.Equal("II", s2025End.EndDivision);
            Assert.Equal(45, s2025End.EndLp);
            Assert.Null(s2025End.HighestTier);
            Assert.Equal(110, s2025End.Wins);
            Assert.Equal(98, s2025End.Losses);

            var s2025Peak = Assert.Single(added, x => x.SeasonId == 18);
            Assert.Null(s2025Peak.EndTier);
            Assert.Equal("MASTER", s2025Peak.HighestTier);
            Assert.Equal("I", s2025Peak.HighestDivision);
            Assert.Equal(120, s2025Peak.HighestLp);

            var s2027Peak = Assert.Single(added, x => x.SeasonId == 24);
            Assert.Equal("DIAMOND", s2027Peak.HighestTier);
            Assert.Equal("IV", s2027Peak.HighestDivision);

            // Re-applying the exact same profile is idempotent (0 changes).
            var (addedAgain, changedAgain) = LoLOpggSeasonMapper.Apply(
                added,
                playerId: 7,
                profile,
                Seasons,
                new HashSet<(string, int)>(),
                overwriteSnapshots: false,
                NowUtc.AddHours(1));
            Assert.Empty(addedAgain);
            Assert.Equal(0, changedAgain);
        }

        /// <summary>
        /// Never touches admin rows, never overwrites client ranks (only fills missing LP/sides/extras), and respects
        /// existing JungleDiff snapshots unless overwriteSnapshots is enabled.
        /// </summary>
        [Fact]
        public void Apply_RespectsAdminClientAndSnapshotPriority()
        {
            var existing = new List<LoLRankedSeason>
            {
                // Admin row on S7: untouchable
                new LoLRankedSeason
                {
                    PlayerId = 1,
                    QueueType = LoLRankOrder.SoloQueue,
                    SeasonId = 7,
                    EndTier = "DIAMOND",
                    EndDivision = "IV",
                    Source = LoLRankedSeason.AdminSource,
                },

                // Client row on S2025 Split 3 (20): has End (no LP), missing Peak and W/L
                new LoLRankedSeason
                {
                    PlayerId = 1,
                    QueueType = LoLRankOrder.SoloQueue,
                    SeasonId = 20,
                    EndTier = "EMERALD",
                    EndDivision = "II",
                    EndLp = null,
                    Source = LoLRankedSeason.ClientSource,
                },
            };

            var profile = new OpggSummonerProfile
            {
                CurrentOpggSeasonId = 33,
                Seasons = new List<OpggSeasonTierEntry>
                {
                    new OpggSeasonTierEntry
                    {
                        OpggSeasonId = 7,
                        GameType = "SOLORANKED",
                        EndRank = new OpggRankInfo { Tier = "SILVER", Division = 1, Lp = 50, Wins = 20, Losses = 10 },
                    },
                    new OpggSeasonTierEntry
                    {
                        OpggSeasonId = 31,
                        GameType = "SOLORANKED",
                        EndRank = new OpggRankInfo { Tier = "EMERALD", Division = 2, Lp = 67, Wins = 80, Losses = 70 },
                        PeakRank = new OpggRankInfo
                        {
                            Tier = "DIAMOND",
                            Division = 4,
                            Lp = 12,
                            RecordedAtUtc = new DateTime(2025, 10, 10, 12, 0, 0, DateTimeKind.Utc),
                        },
                    },

                    // S2025 Flex where JungleDiff already has snapshots on Split 20
                    new OpggSeasonTierEntry
                    {
                        OpggSeasonId = 31,
                        GameType = "FLEXRANKED",
                        EndRank = new OpggRankInfo { Tier = "GOLD", Division = 1, Lp = 80 },
                        PeakRank = new OpggRankInfo
                        {
                            Tier = "PLATINUM",
                            Division = 4,
                            Lp = 10,
                            RecordedAtUtc = new DateTime(2025, 11, 1, 12, 0, 0, DateTimeKind.Utc),
                        },
                    },
                },
            };

            var snapshotSplits = new HashSet<(string, int)> { (LoLRankOrder.FlexQueue, 20) };

            var (added, changed) = LoLOpggSeasonMapper.Apply(
                existing,
                playerId: 1,
                profile,
                Seasons,
                snapshotSplits,
                overwriteSnapshots: false,
                NowUtc);

            // Admin S7 untouched
            var adminRow = existing.Single(x => x.SeasonId == 7);
            Assert.Equal("DIAMOND", adminRow.EndTier);
            Assert.Equal(LoLRankedSeason.AdminSource, adminRow.Source);
            Assert.Null(adminRow.Wins);

            // Client S2025 Solo kept client source, filled matching EndLp, missing Peak, and W/L
            var clientRow = existing.Single(x => x.SeasonId == 20);
            Assert.Equal(LoLRankedSeason.ClientSource, clientRow.Source);
            Assert.Equal("EMERALD", clientRow.EndTier);
            Assert.Equal(67, clientRow.EndLp);
            Assert.Equal("DIAMOND", clientRow.HighestTier);
            Assert.Equal("IV", clientRow.HighestDivision);
            Assert.Equal(80, clientRow.Wins);
            Assert.Equal(70, clientRow.Losses);

            // S2025 Flex skipped End (covered by JungleDiff snapshots), still imported Peak
            var flexRow = Assert.Single(added, x => x.QueueType == LoLRankOrder.FlexQueue && x.SeasonId == 20);
            Assert.Null(flexRow.EndTier);
            Assert.Equal("PLATINUM", flexRow.HighestTier);
            Assert.Equal(2, changed);

            // With overwriteSnapshots=true, Flex End is now written too.
            existing.AddRange(added);
            var (_, changedWithOverwrite) = LoLOpggSeasonMapper.Apply(
                existing,
                playerId: 1,
                profile,
                Seasons,
                snapshotSplits,
                overwriteSnapshots: true,
                NowUtc);
            Assert.Equal(1, changedWithOverwrite);
            Assert.Equal("GOLD", flexRow.EndTier);
        }

        /// <summary>
        /// Enriches the running ranked season with W/L and main champion even when the running split is only backed
        /// by JungleDiff snapshots, or when OP.GG's peak landed on an earlier split of the same ranked season.
        /// </summary>
        [Fact]
        public void Apply_EnrichesCurrentSeasonWithWinsLossesAndMainChampion()
        {
            var profile = new OpggSummonerProfile
            {
                CurrentOpggSeasonId = 33,
                Seasons = new List<OpggSeasonTierEntry>
                {
                    // Peak occurred during 2026 Split 1 (21)
                    new OpggSeasonTierEntry
                    {
                        OpggSeasonId = 33,
                        GameType = "SOLORANKED",
                        IsCurrentSeason = true,
                        PeakRank = new OpggRankInfo
                        {
                            Tier = "DIAMOND",
                            Division = 3,
                            Lp = 40,
                            RecordedAtUtc = new DateTime(2026, 2, 15, 12, 0, 0, DateTimeKind.Utc),
                        },
                    },
                },
                CurrentQueueRecords = new Dictionary<string, (int Wins, int Losses)>
                {
                    ["SOLORANKED"] = (95, 82),
                    ["FLEXRANKED"] = (20, 15),
                },
                MostChampions = new List<OpggChampionStat>
                {
                    new OpggChampionStat { ChampionId = 103, ChampionName = "Ahri", Games = 64, Wins = 38, Losses = 26 },
                },
            };

            // Flex has JungleDiff snapshots on current Split 23; Solo only has the OP.GG peak on Split 21.
            var snapshotSplits = new HashSet<(string, int)> { (LoLRankOrder.FlexQueue, 23) };

            var (added, changed) = LoLOpggSeasonMapper.Apply(
                Array.Empty<LoLRankedSeason>(),
                playerId: 4,
                profile,
                Seasons,
                snapshotSplits,
                overwriteSnapshots: false,
                NowUtc);

            Assert.Equal(2, changed);
            Assert.Equal(2, added.Count);

            // Solo fell back to Split 21 (same RankedSeason "S2026") and attached W/L + main champion.
            var solo = Assert.Single(added, x => x.QueueType == LoLRankOrder.SoloQueue && x.SeasonId == 21);
            Assert.Equal("DIAMOND", solo.HighestTier);
            Assert.Equal(95, solo.Wins);
            Assert.Equal(82, solo.Losses);
            Assert.Equal(103, solo.MainChampionId);
            Assert.Equal("Ahri", solo.MainChampionName);
            Assert.Equal(64, solo.MainChampionGames);
            Assert.Equal(38, solo.MainChampionWins);

            // Flex created an enrichment row on Split 23 (backed by snapshots) with W/L and without Solo's main champion.
            var flex = Assert.Single(added, x => x.QueueType == LoLRankOrder.FlexQueue && x.SeasonId == 23);
            Assert.Equal(20, flex.Wins);
            Assert.Equal(15, flex.Losses);
            Assert.Null(flex.MainChampionName);

            // Verify LoLSeasonSummaryBuilder surfaces all of them cleanly on the S2026 season summary.
            var summary = LoLSeasonSummaryBuilder.Build(
                Seasons,
                added,
                new[]
                {
                    new LoLRankSnapshot(LoLRankOrder.FlexQueue, "PLATINUM", "II", 50, new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc), 23),
                },
                NowUtc);

            var soloS2026 = summary.Queues.Single(q => q.QueueType == LoLRankOrder.SoloQueue).Seasons.Single(s => s.Name == "S2026");
            Assert.Equal(95, soloS2026.Wins);
            Assert.Equal(82, soloS2026.Losses);
            Assert.Equal("Ahri", soloS2026.MainChampionName);
            Assert.Equal(64, soloS2026.MainChampionGames);

            var flexS2026 = summary.Queues.Single(q => q.QueueType == LoLRankOrder.FlexQueue).Seasons.Single(s => s.Name == "S2026");
            Assert.Equal("PLATINUM", flexS2026.Peak!.Tier);
            Assert.Equal(20, flexS2026.Wins);
            Assert.Equal(15, flexS2026.Losses);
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
    }
}
