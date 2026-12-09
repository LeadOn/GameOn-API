// <copyright file="LoLCustomGameImportPolicyTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Matches
{
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using Xunit;

    /// <summary>
    /// What a custom game import may do to a stored game, and what it may claim.
    /// </summary>
    public class LoLCustomGameImportPolicyTests
    {
        /// <summary>
        /// A stored custom game is replaced, kept or protected depending on who sends what.
        /// </summary>
        /// <param name="fromPlayer">A player's client rather than an admin.</param>
        /// <param name="participants">Stored participants.</param>
        /// <param name="frames">Stored timeline frames.</param>
        /// <param name="bringsTimeline">The import carries a timeline.</param>
        /// <param name="expected">The decision.</param>
        [Theory]
        [InlineData(true, 10, 0, true, LoLCustomGameReplacement.Replace)]
        [InlineData(true, 10, 0, false, LoLCustomGameReplacement.KeepStored)]
        [InlineData(true, 10, 40, true, LoLCustomGameReplacement.KeepStored)]
        [InlineData(true, 0, 0, false, LoLCustomGameReplacement.Replace)]
        [InlineData(false, 10, 40, false, LoLCustomGameReplacement.KeepStored)]
        [InlineData(false, 10, 40, true, LoLCustomGameReplacement.Replace)]
        [InlineData(false, 10, 0, false, LoLCustomGameReplacement.Replace)]
        public void DecidesOnAStoredCustomGame(bool fromPlayer, int participants, int frames, bool bringsTimeline, LoLCustomGameReplacement expected)
        {
            Assert.Equal(expected, LoLCustomGameImportPolicy.Decide(fromPlayer, 3130, participants, frames, bringsTimeline));
        }

        /// <summary>
        /// A matchmade game stored under the same match ID is never replaced, even by an admin.
        /// </summary>
        /// <param name="fromPlayer">A player's client rather than an admin.</param>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void NeverReplacesAMatchmadeGame(bool fromPlayer)
        {
            Assert.Equal(LoLCustomGameReplacement.RefuseMatchmade, LoLCustomGameImportPolicy.Decide(fromPlayer, 420, 10, 0, bringsTimeline: true));
        }

        /// <summary>
        /// Only queue 0, no queue, or a queue from 3000 up is a custom lobby.
        /// </summary>
        /// <param name="queueId">The queue.</param>
        /// <param name="expected">Whether it is custom.</param>
        [Theory]
        [InlineData(null, true)]
        [InlineData(0, true)]
        [InlineData(3100, true)]
        [InlineData(420, false)]
        [InlineData(450, false)]
        [InlineData(2999, false)]
        public void TellsCustomQueues(int? queueId, bool expected)
        {
            Assert.Equal(expected, LoLCustomGameImportPolicy.IsCustomQueue(queueId));
        }

        /// <summary>
        /// A platform ID becomes part of the match ID, so only a short alphanumeric one is accepted.
        /// </summary>
        /// <param name="platformId">The platform ID.</param>
        /// <param name="expected">Whether it is accepted.</param>
        [Theory]
        [InlineData("EUW1", true)]
        [InlineData("na1", true)]
        [InlineData("EUW1_", false)]
        [InlineData("E", false)]
        [InlineData("EUW1EUW1EUW1", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void ValidatesPlatforms(string? platformId, bool expected)
        {
            Assert.Equal(expected, LoLCustomGameImportPolicy.IsValidPlatform(platformId));
        }
    }
}
