// <copyright file="ValStatsQueueFilterTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Valorant.Matches
{
    using GameOn.Application.Valorant.Matches.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// The games that count towards the Valorant stats and awards.
    /// </summary>
    public class ValStatsQueueFilterTests
    {
        /// <summary>
        /// Games played against real opponents with rounds count.
        /// </summary>
        /// <param name="queueId">Normalized queue ID.</param>
        [Theory]
        [InlineData(ValStatsQueueFilter.CompetitiveQueueId)]
        [InlineData("unrated")]
        [InlineData("swiftplay")]
        [InlineData("premier")]
        public void RoundBasedQueuesCount(string queueId)
        {
            var counted = new[] { Participation(queueId) }.AsQueryable().CountedGamesOnly().ToList();

            Assert.Single(counted);
        }

        /// <summary>
        /// Customs, both deathmatch modes, and games whose queue is unknown are left out.
        /// </summary>
        /// <param name="queueId">Normalized queue ID.</param>
        [Theory]
        [InlineData("custom")]
        [InlineData("deathmatch")]
        [InlineData("hurm")]
        [InlineData("unknown")]
        [InlineData(null)]
        public void ExcludedQueuesDoNotCount(string? queueId)
        {
            var counted = new[] { Participation(queueId) }.AsQueryable().CountedGamesOnly().ToList();

            Assert.Empty(counted);
        }

        /// <summary>
        /// A remake never counts, even in a counted queue.
        /// </summary>
        [Fact]
        public void RemakesDoNotCount()
        {
            var counted = new[] { Participation(ValStatsQueueFilter.CompetitiveQueueId, isRemake: true) }.AsQueryable().CountedGamesOnly().ToList();

            Assert.Empty(counted);
        }

        /// <summary>
        /// The filter keeps the counted participations of a mixed history, in order.
        /// </summary>
        [Fact]
        public void KeepsOnlyCountedParticipations()
        {
            var participants = new List<ValGameParticipant>
            {
                Participation("competitive", id: 1),
                Participation("deathmatch", id: 2),
                Participation("unrated", id: 3),
                Participation("competitive", isRemake: true, id: 4),
                Participation("custom", id: 5),
                Participation("swiftplay", id: 6),
            };

            var counted = participants.AsQueryable().CountedGamesOnly().Select(x => x.Id).ToList();

            Assert.Equal(new[] { 1, 3, 6 }, counted);
        }

        private static ValGameParticipant Participation(string? queueId, bool isRemake = false, int id = 1)
        {
            return new ValGameParticipant
            {
                Id = id,
                MatchId = $"match-{id}",
                Game = new ValGame { MatchId = $"match-{id}", QueueId = queueId, IsRemake = isRemake },
            };
        }
    }
}
