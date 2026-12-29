// <copyright file="LoLGameRankChangeCalculatorTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Matches
{
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// LP pinned from a League client's reading around one game.
    /// </summary>
    public class LoLGameRankChangeCalculatorTests
    {
        /// <summary>
        /// A win read by the client gives its exact gain.
        /// </summary>
        [Fact]
        public void WinGivesItsGain()
        {
            var change = LoLGameRankChangeCalculator.FromClientReport(Report(("GOLD", "II", 40, 10, 8), ("GOLD", "II", 61, 11, 8)), win: true);

            Assert.NotNull(change);
            Assert.Equal(21, change!.LeaguePointsChange);
            Assert.Equal(40, change.LeaguePointsBefore);
            Assert.Equal(61, change.LeaguePointsAfter);
        }

        /// <summary>
        /// A change no single game can make is not taken from the client's word.
        /// </summary>
        [Fact]
        public void ImplausibleGainIsRefused()
        {
            Assert.Null(LoLGameRankChangeCalculator.FromClientReport(Report(("GOLD", "IV", 0, 10, 8), ("PLATINUM", "II", 50, 11, 8)), win: true));
        }

        /// <summary>
        /// Ranked Rush / high-MMR division skips on a win (up to 500 LP) are accepted, while losses stay capped at 100 LP.
        /// </summary>
        [Fact]
        public void RankedRushWinSkipIsAcceptedAndLargeLossIsRefused()
        {
            var skip = LoLGameRankChangeCalculator.FromClientReport(Report(("IRON", "IV", 80, 1, 0), ("IRON", "II", 30, 2, 0)), win: true);
            Assert.NotNull(skip);
            Assert.Equal(150, skip!.LeaguePointsChange);

            Assert.Null(LoLGameRankChangeCalculator.FromClientReport(Report(("GOLD", "II", 50, 10, 8), ("GOLD", "IV", 90, 10, 9)), win: false));
        }

        /// <summary>
        /// A promotion counts across the division boundary, though the LP figure drops.
        /// </summary>
        [Fact]
        public void PromotionCountsAcrossDivisions()
        {
            var change = LoLGameRankChangeCalculator.FromClientReport(Report(("GOLD", "I", 90, 10, 8), ("PLATINUM", "IV", 10, 11, 8)), win: true);

            Assert.Equal(20, change!.LeaguePointsChange);
        }

        /// <summary>
        /// A loss at 0 LP under demotion protection is a genuine 0.
        /// </summary>
        [Fact]
        public void ProtectedLossIsZero()
        {
            var change = LoLGameRankChangeCalculator.FromClientReport(Report(("SILVER", "IV", 0, 3, 5), ("SILVER", "IV", 0, 3, 6)), win: false);

            Assert.Equal(0, change!.LeaguePointsChange);
        }

        /// <summary>
        /// A reading that contradicts match-v5's result is not used.
        /// </summary>
        [Fact]
        public void ResultMismatchIsRejected()
        {
            Assert.Null(LoLGameRankChangeCalculator.FromClientReport(Report(("GOLD", "II", 40, 10, 8), ("GOLD", "II", 61, 11, 8)), win: false));
        }

        /// <summary>
        /// A win that cost LP (a dodge in between, say) is not the game's alone.
        /// </summary>
        [Fact]
        public void WinThatLostLpIsRejected()
        {
            Assert.Null(LoLGameRankChangeCalculator.FromClientReport(Report(("GOLD", "II", 40, 10, 8), ("GOLD", "II", 35, 11, 8)), win: true));
        }

        /// <summary>
        /// Two games between the readings cannot be split.
        /// </summary>
        [Fact]
        public void TwoGamesApartIsRejected()
        {
            Assert.Null(LoLGameRankChangeCalculator.FromClientReport(Report(("GOLD", "II", 40, 10, 8), ("GOLD", "II", 80, 12, 8)), win: true));
        }

        /// <summary>
        /// Master and above share one LP scale.
        /// </summary>
        [Fact]
        public void MasterUsesItsLp()
        {
            var change = LoLGameRankChangeCalculator.FromClientReport(Report(("MASTER", "I", 120, 50, 40), ("MASTER", "I", 101, 50, 41)), win: false);

            Assert.Equal(-19, change!.LeaguePointsChange);
        }

        private static LoLGameClientRankReport Report(
            (string Tier, string Rank, int Lp, int Wins, int Losses) before,
            (string Tier, string Rank, int Lp, int Wins, int Losses) after)
            => new LoLGameClientRankReport
            {
                MatchId = "EUW1_1",
                Puuid = "p",
                QueueType = "RANKED_SOLO_5x5",
                TierBefore = before.Tier,
                RankBefore = before.Rank,
                LeaguePointsBefore = before.Lp,
                WinsBefore = before.Wins,
                LossesBefore = before.Losses,
                TierAfter = after.Tier,
                RankAfter = after.Rank,
                LeaguePointsAfter = after.Lp,
                WinsAfter = after.Wins,
                LossesAfter = after.Losses,
            };
    }
}
