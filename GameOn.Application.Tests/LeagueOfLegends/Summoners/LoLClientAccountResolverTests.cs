// <copyright file="LoLClientAccountResolverTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Summoners
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using Xunit;

    /// <summary>
    /// Tests for <see cref="LoLClientAccountResolver"/>.
    /// </summary>
    public class LoLClientAccountResolverTests
    {
        /// <summary>
        /// A Riot ID splits on its last '#', trimmed.
        /// </summary>
        /// <param name="riotId">The Riot ID.</param>
        /// <param name="name">The expected name.</param>
        /// <param name="tag">The expected tag.</param>
        [Theory]
        [InlineData("LeadOn#EUW", "LeadOn", "EUW")]
        [InlineData(" Le#Don #EUW1 ", "Le#Don", "EUW1")]
        [InlineData("LeadOn#", null, null)]
        [InlineData("#EUW", null, null)]
        [InlineData("LeadOn", null, null)]
        [InlineData("LeadOn# ", null, null)]
        [InlineData(" #EUW", null, null)]
        [InlineData(null, null, null)]
        public void SplitRiotId_SplitsOnTheLastHash(string? riotId, string? name, string? tag)
        {
            var (actualName, actualTag) = LoLClientAccountResolver.SplitRiotId(riotId);

            Assert.Equal(name, actualName);
            Assert.Equal(tag, actualTag);
        }
    }
}
