// <copyright file="ValorantRrDeltaCalculatorTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Valorant.Players
{
    using GameOn.Application.Valorant.Players.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// The RR a ranked match really moved, rebuilt from the Elo rather than Riot's announced change.
    /// </summary>
    public class ValorantRrDeltaCalculatorTests
    {
        private const string Act = "act-1";

        private static readonly DateTime Start = new(2026, 12, 1, 18, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// A loss absorbed at 0 RR only moves the RR held before the match, whatever Riot announced.
        /// </summary>
        [Fact]
        public void LossAbsorbedAtZeroMovesOnlyTheRrHeld()
        {
            // Gold 1 (tier 12) with 4 RR, loss announced -22, RR left at 0.
            var entry = Entry(tier: 12, rr: 0, lastChange: -22, tierBefore: 12, rrBefore: 4);

            Assert.Equal(-4, ValorantRrDeltaCalculator.FromBeforeMatch(entry));
        }

        /// <summary>
        /// A promotion counts the RR gained across the tier boundary.
        /// </summary>
        [Fact]
        public void PromotionCountsAcrossTheTier()
        {
            // Gold 1 with 90 RR to Gold 2 with 12 RR, announced +16.
            var entry = Entry(tier: 13, rr: 12, lastChange: 16, tierBefore: 12, rrBefore: 90);

            Assert.Equal(22, ValorantRrDeltaCalculator.FromBeforeMatch(entry));
        }

        /// <summary>
        /// A demotion counts the RR lost across the tier boundary.
        /// </summary>
        [Fact]
        public void DemotionCountsAcrossTheTier()
        {
            // Gold 2 with 5 RR to Gold 1 with 80 RR.
            var entry = Entry(tier: 12, rr: 80, lastChange: -30, tierBefore: 13, rrBefore: 5);

            Assert.Equal(-25, ValorantRrDeltaCalculator.FromBeforeMatch(entry));
        }

        /// <summary>
        /// Without the tier or the RR held before the match, the change cannot be told.
        /// </summary>
        /// <param name="tierBefore">Tier before the match.</param>
        /// <param name="rrBefore">RR before the match.</param>
        [Theory]
        [InlineData(null, 40)]
        [InlineData(12, null)]
        [InlineData(null, null)]
        public void WithoutBeforeMatchDetailIsUnknown(int? tierBefore, int? rrBefore)
        {
            var entry = Entry(tier: 12, rr: 50, lastChange: 10, tierBefore: tierBefore, rrBefore: rrBefore);

            Assert.Null(ValorantRrDeltaCalculator.FromBeforeMatch(entry));
        }

        /// <summary>
        /// A match played or ended outside the ranked ladder (unranked, placements) has no RR change.
        /// </summary>
        /// <param name="tierBefore">Tier before the match.</param>
        /// <param name="tierAfter">Tier after the match.</param>
        [Theory]
        [InlineData(0, 12)]
        [InlineData(2, 12)]
        [InlineData(12, 0)]
        public void OutsideTheLadderIsUnknown(int tierBefore, int tierAfter)
        {
            var entry = Entry(tier: tierAfter, rr: 50, lastChange: 10, tierBefore: tierBefore, rrBefore: 40);

            Assert.Null(ValorantRrDeltaCalculator.FromBeforeMatch(entry));
        }

        /// <summary>
        /// From Iron 1 the Elo formula applies.
        /// </summary>
        [Fact]
        public void IronOneIsOnTheLadder()
        {
            var entry = Entry(tier: 3, rr: 30, lastChange: 20, tierBefore: 3, rrBefore: 10);

            Assert.Equal(20, ValorantRrDeltaCalculator.FromBeforeMatch(entry));
        }

        /// <summary>
        /// From Immortal on, the Elo is not trusted: within one tier the change is the RR difference.
        /// </summary>
        /// <param name="tier">Immortal or Radiant tier, kept over the match.</param>
        [Theory]
        [InlineData(24)]
        [InlineData(25)]
        [InlineData(27)]
        public void ImmortalWithinOneTierReadsTheRr(int tier)
        {
            var entry = Entry(tier: tier, rr: 170, lastChange: 18, tierBefore: tier, rrBefore: 150);
            entry.Elo = 123_456;

            Assert.Equal(20, ValorantRrDeltaCalculator.FromBeforeMatch(entry));
        }

        /// <summary>
        /// A tier change that enters, leaves or stays above Immortal cannot be told.
        /// </summary>
        /// <param name="tierBefore">Tier before the match.</param>
        /// <param name="tierAfter">Tier after the match.</param>
        [Theory]
        [InlineData(23, 24)]
        [InlineData(24, 23)]
        [InlineData(24, 25)]
        public void ImmortalTierChangeIsUnknown(int tierBefore, int tierAfter)
        {
            var entry = Entry(tier: tierAfter, rr: 10, lastChange: 20, tierBefore: tierBefore, rrBefore: 90);

            Assert.Null(ValorantRrDeltaCalculator.FromBeforeMatch(entry));
        }

        /// <summary>
        /// Entries carrying the before-match detail use it rather than the previous entry.
        /// </summary>
        [Fact]
        public void FillAllPrefersTheBeforeMatchDetail()
        {
            var first = Match(1, tier: 12, rr: 50, at: 0);

            // A match is missing in between: the previous Elo (950) would give +30, the detail gives +10.
            var second = Match(2, tier: 12, rr: 80, at: 2);
            second.TierBeforeId = 12;
            second.RrBeforeUpdate = 70;

            ValorantRrDeltaCalculator.FillAll(new[] { first, second });

            Assert.Equal(10, second.RrDelta);
        }

        /// <summary>
        /// Older entries fall back on the Elo of the previous match of the same act; the first one stays unknown.
        /// </summary>
        [Fact]
        public void FillAllFallsBackOnThePreviousElo()
        {
            var first = Match(1, tier: 12, rr: 50, at: 0);
            var second = Match(2, tier: 13, rr: 5, at: 1);
            var third = Match(3, tier: 12, rr: 90, at: 2);

            ValorantRrDeltaCalculator.FillAll(new[] { first, second, third });

            Assert.Null(first.RrDelta);
            Assert.Equal(55, second.RrDelta);
            Assert.Equal(-15, third.RrDelta);
        }

        /// <summary>
        /// The fallback never reaches across two acts.
        /// </summary>
        [Fact]
        public void FillAllDoesNotFallBackAcrossActs()
        {
            var first = Match(1, tier: 12, rr: 50, at: 0);
            var second = Match(2, tier: 12, rr: 70, at: 1);
            second.SeasonId = "act-2";

            ValorantRrDeltaCalculator.FillAll(new[] { first, second });

            Assert.Null(second.RrDelta);
        }

        /// <summary>
        /// The fallback only applies below Immortal and on the ranked ladder, on both entries.
        /// </summary>
        /// <param name="previousTier">Tier of the previous entry.</param>
        /// <param name="tier">Tier of the entry.</param>
        [Theory]
        [InlineData(23, 24)]
        [InlineData(24, 24)]
        [InlineData(24, 23)]
        [InlineData(0, 12)]
        [InlineData(12, 0)]
        public void FillAllDoesNotFallBackOutsideTheVerifiedLadder(int previousTier, int tier)
        {
            var first = Match(1, tier: previousTier, rr: 50, at: 0);
            var second = Match(2, tier: tier, rr: 70, at: 1);

            ValorantRrDeltaCalculator.FillAll(new[] { first, second });

            Assert.Null(second.RrDelta);
        }

        /// <summary>
        /// An entry with the before-match detail that cannot be told stays unknown: it does not fall back.
        /// </summary>
        [Fact]
        public void FillAllDoesNotFallBackWhenTheDetailIsThere()
        {
            var first = Match(1, tier: 12, rr: 50, at: 0);

            // The detail says unranked before the match: unknown, even though the previous Elo would answer.
            var second = Match(2, tier: 12, rr: 70, at: 1);
            second.TierBeforeId = 0;
            second.RrBeforeUpdate = 0;

            ValorantRrDeltaCalculator.FillAll(new[] { first, second });

            Assert.Null(second.RrDelta);
        }

        /// <summary>
        /// Entries without a match are left alone and never serve as the previous match.
        /// </summary>
        [Fact]
        public void FillAllIgnoresEntriesWithoutMatch()
        {
            var first = Match(1, tier: 12, rr: 50, at: 0);
            var noMatch = Match(2, tier: 12, rr: 99, at: 1);
            noMatch.MatchId = null;
            noMatch.RrDelta = 7;
            var third = Match(3, tier: 12, rr: 70, at: 2);

            var changed = ValorantRrDeltaCalculator.FillAll(new[] { first, noMatch, third });

            Assert.Equal(7, noMatch.RrDelta);
            Assert.Equal(20, third.RrDelta);
            Assert.Equal(1, changed);
        }

        /// <summary>
        /// Entries are read oldest first (by date, then ID), whatever the order given.
        /// </summary>
        [Fact]
        public void FillAllReadsOldestFirst()
        {
            var first = Match(1, tier: 12, rr: 50, at: 0);
            var second = Match(2, tier: 12, rr: 60, at: 1);

            // Same date as the second one, higher ID: read after it.
            var third = Match(3, tier: 12, rr: 40, at: 1);

            ValorantRrDeltaCalculator.FillAll(new[] { third, second, first });

            Assert.Null(first.RrDelta);
            Assert.Equal(10, second.RrDelta);
            Assert.Equal(-20, third.RrDelta);
        }

        /// <summary>
        /// The count returned is the number of deltas that changed: a second pass changes nothing, and a stale
        /// delta that becomes unknown counts.
        /// </summary>
        [Fact]
        public void FillAllCountsTheDeltasChanged()
        {
            var first = Match(1, tier: 12, rr: 50, at: 0);
            first.RrDelta = 12;
            var second = Match(2, tier: 12, rr: 70, at: 1);
            var third = Match(3, tier: 12, rr: 60, at: 2);
            third.RrDelta = -10;
            var entries = new[] { first, second, third };

            Assert.Equal(2, ValorantRrDeltaCalculator.FillAll(entries));
            Assert.Null(first.RrDelta);
            Assert.Equal(0, ValorantRrDeltaCalculator.FillAll(entries));
        }

        private static ValorantRankHistory Entry(int tier, int rr, int lastChange, int? tierBefore, int? rrBefore)
        {
            return new ValorantRankHistory
            {
                MatchId = "match",
                SeasonId = Act,
                TierId = tier,
                RankedRating = rr,
                Elo = Elo(tier, rr),
                LastChange = lastChange,
                TierBeforeId = tierBefore,
                RrBeforeUpdate = rrBefore,
                CreatedOn = Start,
            };
        }

        private static ValorantRankHistory Match(int id, int tier, int rr, int at)
        {
            return new ValorantRankHistory
            {
                Id = id,
                MatchId = $"match-{id}",
                SeasonId = Act,
                TierId = tier,
                RankedRating = rr,
                Elo = Elo(tier, rr),
                CreatedOn = Start.AddHours(at),
            };
        }

        // Below Immortal, the Elo HenrikDev gives is (tier - 3) * 100 + RR.
        private static int Elo(int tier, int rr) => tier >= 3 ? ((tier - 3) * 100) + rr : 0;
    }
}
