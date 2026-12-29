// <copyright file="LoLRankOrderTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Summoners
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using Xunit;

    /// <summary>
    /// Tests for <see cref="LoLRankOrder"/>.
    /// </summary>
    public class LoLRankOrderTests
    {
        /// <summary>
        /// A tier is read whatever its case; a word for none, or anything else, is no tier.
        /// </summary>
        /// <param name="raw">The tier as sent.</param>
        /// <param name="expected">The tier read.</param>
        [Theory]
        [InlineData("gold", "GOLD")]
        [InlineData(" Emerald ", "EMERALD")]
        [InlineData("CHALLENGER", "CHALLENGER")]
        [InlineData("NONE", null)]
        [InlineData("UNRANKED", null)]
        [InlineData("", null)]
        [InlineData(null, null)]
        [InlineData("WOOD", null)]
        public void Tier_ReadsTheWhitelistOnly(string? raw, string? expected)
        {
            Assert.Equal(expected, LoLRankOrder.Tier(raw));
        }

        /// <summary>
        /// The client's « NA » and an empty division are readable; anything else beyond I to IV is not.
        /// </summary>
        [Fact]
        public void IsReadable_AcceptsTheWordsForNone()
        {
            Assert.True(LoLRankOrder.IsReadableTier("UNRANKED"));
            Assert.True(LoLRankOrder.IsReadableTier(null));
            Assert.False(LoLRankOrder.IsReadableTier("WOOD"));
            Assert.True(LoLRankOrder.IsReadableDivision("NA"));
            Assert.True(LoLRankOrder.IsReadableDivision("NONE"));
            Assert.True(LoLRankOrder.IsReadableDivision("iv"));
            Assert.False(LoLRankOrder.IsReadableDivision("V"));
        }

        /// <summary>
        /// From Master up the division is stored as « I » and shown as none; below, it must be readable.
        /// </summary>
        [Fact]
        public void Division_IsLeagueV4sWay()
        {
            Assert.Equal("I", LoLRankOrder.Division("MASTER", "NA"));
            Assert.Null(LoLRankOrder.Shown("GRANDMASTER", "I"));
            Assert.Equal("II", LoLRankOrder.Division("GOLD", "ii"));
            Assert.Null(LoLRankOrder.Division("GOLD", "NA"));
            Assert.Equal("II", LoLRankOrder.Shown("GOLD", "II"));
        }

        /// <summary>
        /// Ranks compare tier, then division, then LP, and the apex tiers stay apart.
        /// </summary>
        [Fact]
        public void Score_OrdersTierDivisionThenLp()
        {
            Assert.True(LoLRankOrder.Score("GOLD", "I", 0) > LoLRankOrder.Score("GOLD", "II", 99));
            Assert.True(LoLRankOrder.Score("PLATINUM", "IV", 0) > LoLRankOrder.Score("GOLD", "I", 99));
            Assert.True(LoLRankOrder.Score("GOLD", "II", 84) > LoLRankOrder.Score("GOLD", "II", null));
            Assert.True(LoLRankOrder.Score("GRANDMASTER", "I", 0) > LoLRankOrder.Score("MASTER", "I", 900));
        }
    }
}
