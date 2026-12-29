// <copyright file="LoLHomeLpCalculatorTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Home
{
    using GameOn.Application.LeagueOfLegends.Home.Services;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// Tests for <see cref="LoLHomeLpCalculator"/> across normal weeks, no-reset splits and season resets (Ranked Rush).
    /// </summary>
    public class LoLHomeLpCalculatorTests
    {
        private static readonly LoLSeason[] Seasons =
        {
            new LoLSeason { Id = 22, Year = 2026, Split = 2, RankedSeason = "S2026", StartsOn = new DateTime(2026, 4, 29, 11, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2026, 7, 28, 22, 59, 59, DateTimeKind.Utc) },
            new LoLSeason { Id = 23, Year = 2026, Split = 3, RankedSeason = "S2026", StartsOn = new DateTime(2026, 7, 29, 11, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2027, 1, 6, 23, 59, 0, DateTimeKind.Utc) },
            new LoLSeason { Id = 24, Year = 2027, Split = 1, RankedSeason = "S2027", StartsOn = new DateTime(2027, 1, 7, 12, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2027, 4, 6, 22, 59, 0, DateTimeKind.Utc) },
        };

        /// <summary>
        /// Across the S2026 -> S2027 Ranked Rush reset (Emerald II -> Iron IV -> Bronze II), weekly and daily deltas
        /// measure the new season climb instead of subtracting the S2026 rank.
        /// </summary>
        [Fact]
        public void Compute_AcrossSeasonReset_CountsNewSeasonClimbOnly()
        {
            var thisWeekStart = new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc);
            var endS2026 = Snap(1, "EMERALD", "II", 50, 120, 110, new DateTime(2027, 1, 4, 20, 0, 0, DateTimeKind.Utc), 23);
            var placeS2027 = Snap(1, "IRON", "IV", 0, 1, 0, new DateTime(2027, 1, 7, 14, 0, 0, DateTimeKind.Utc), 24);
            var endJan7 = Snap(1, "IRON", "I", 50, 4, 0, new DateTime(2027, 1, 7, 22, 0, 0, DateTimeKind.Utc), 24);
            var jan9 = Snap(1, "BRONZE", "II", 20, 8, 1, new DateTime(2027, 1, 9, 20, 0, 0, DateTimeKind.Utc), 24);

            // Player 2 only completed the single placement game in S2027: should not produce a -2250 LP spike.
            var p2EndS2026 = Snap(2, "EMERALD", "II", 50, 80, 75, new DateTime(2027, 1, 4, 18, 0, 0, DateTimeKind.Utc), 23);
            var p2PlaceS2027 = Snap(2, "IRON", "IV", 0, 1, 0, new DateTime(2027, 1, 7, 16, 0, 0, DateTimeKind.Utc), 24);

            var all = new[] { endS2026, placeS2027, endJan7, jan9, p2EndS2026, p2PlaceS2027 };
            var (netWeekly, byPlayer) = LoLHomeLpCalculator.ComputeWeekly(all, Seasons, thisWeekStart);

            // Player 1: Iron IV 0 LP (0) -> Bronze II 20 LP (620) = +620 LP. Player 2: skipped (no delta yet).
            Assert.Equal(620, netWeekly);
            Assert.Single(byPlayer);
            Assert.Equal(620, byPlayer[1]);

            var beforeWeek = new Dictionary<(int, string), LoLHomeRankSnapshot>
            {
                [(1, LoLRankOrder.SoloQueue)] = endS2026,
                [(2, LoLRankOrder.SoloQueue)] = p2EndS2026,
            };
            var daily = LoLHomeLpCalculator.ComputeDaily(
                new[] { placeS2027, endJan7, jan9, p2PlaceS2027 },
                beforeWeek,
                Seasons,
                utc => DateOnly.FromDateTime(utc));

            // Jan 7: Iron IV 0 -> Iron I 50 = +350 LP (Player 2 skipped). Jan 9: Iron I 50 (350) -> Bronze II 20 (620) = +270 LP.
            Assert.Equal(350, daily[new DateOnly(2027, 1, 7)]);
            Assert.Equal(270, daily[new DateOnly(2027, 1, 9)]);
        }

        /// <summary>
        /// A player returning months into S2027 after last playing in S2026 does not tank the day's LP delta on placement.
        /// </summary>
        [Fact]
        public void ComputeDaily_ReturningPlayerMonthsAfterReset_DoesNotDropAgainstOldSeason()
        {
            var oldS2026 = Snap(1, "DIAMOND", "IV", 40, 200, 190, new DateTime(2026, 12, 20, 18, 0, 0, DateTimeKind.Utc), 23);
            var firstS2027 = Snap(1, "IRON", "IV", 0, 1, 0, new DateTime(2027, 3, 15, 19, 0, 0, DateTimeKind.Utc), 24);

            var daily = LoLHomeLpCalculator.ComputeDaily(
                new[] { firstS2027 },
                new Dictionary<(int, string), LoLHomeRankSnapshot> { [(1, LoLRankOrder.SoloQueue)] = oldS2026 },
                Seasons,
                utc => DateOnly.FromDateTime(utc));

            Assert.Empty(daily);
        }

        /// <summary>
        /// A split transition without a rank reset (S2026 Split 2 -> Split 3) preserves normal LP subtraction.
        /// </summary>
        [Fact]
        public void Compute_AcrossNoResetSplitBoundary_SubtractsNormally()
        {
            var thisWeekStart = new DateTime(2026, 7, 27, 0, 0, 0, DateTimeKind.Utc);
            var split2 = Snap(1, "GOLD", "II", 40, 50, 45, new DateTime(2026, 7, 25, 20, 0, 0, DateTimeKind.Utc), 22);
            var split3 = Snap(1, "GOLD", "II", 85, 52, 45, new DateTime(2026, 7, 30, 20, 0, 0, DateTimeKind.Utc), 23);

            var (netWeekly, byPlayer) = LoLHomeLpCalculator.ComputeWeekly(new[] { split2, split3 }, Seasons, thisWeekStart);

            Assert.Equal(45, netWeekly);
            Assert.Equal(45, byPlayer[1]);
        }

        private static LoLHomeRankSnapshot Snap(int playerId, string tier, string rank, int lp, int wins, int losses, DateTime on, int? seasonId)
            => new LoLHomeRankSnapshot(playerId, LoLRankOrder.SoloQueue, tier, rank, lp, wins, losses, on, seasonId);
    }
}
