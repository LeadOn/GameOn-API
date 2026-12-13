// <copyright file="LoLClientProfilePolicyTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Summoners
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using Xunit;

    /// <summary>
    /// Tests for <see cref="LoLClientProfilePolicy"/>.
    /// </summary>
    public class LoLClientProfilePolicyTests
    {
        /// <summary>
        /// The report the client of a ranked account sent on 2026-12-13 is readable, words for none included.
        /// </summary>
        [Fact]
        public void Problem_AcceptsARealReport()
        {
            Assert.Null(LoLClientProfilePolicy.Problem(LoLClientProfileSamples.Report()));
        }

        /// <summary>
        /// An unknown tier, division, queue or season is refused, and so is a queue sent twice.
        /// </summary>
        [Fact]
        public void Problem_RefusesWhatCouldNotBeStored()
        {
            var tier = LoLClientProfileSamples.Report();
            tier.Queues[0].HighestTier = "WOOD";
            Assert.Equal("Unknown tier.", LoLClientProfilePolicy.Problem(tier));

            var division = LoLClientProfileSamples.Report();
            division.Queues[0].PreviousEndDivision = "V";
            Assert.Equal("Unknown division.", LoLClientProfilePolicy.Problem(division));

            var queue = LoLClientProfileSamples.Report();
            queue.Queues[1].QueueType = "RANKED_TFT";
            Assert.Equal("Unknown ranked queue.", LoLClientProfilePolicy.Problem(queue));

            var twice = LoLClientProfileSamples.Report();
            twice.Queues[1].QueueType = twice.Queues[0].QueueType;
            Assert.Equal("Unknown ranked queue.", LoLClientProfilePolicy.Problem(twice));

            var season = LoLClientProfileSamples.Report();
            season.Season!.Id = 0;
            Assert.Equal("Unknown season.", LoLClientProfilePolicy.Problem(season));

            var previous = LoLClientProfileSamples.Report();
            previous.PreviousSeasonId = 23;
            Assert.Equal("Unknown previous season.", LoLClientProfilePolicy.Problem(previous));

            var account = LoLClientProfileSamples.Report();
            account.Puuid = null;
            account.RiotId = " ";
            Assert.Equal("Missing account.", LoLClientProfilePolicy.Problem(account));
        }
    }
}
