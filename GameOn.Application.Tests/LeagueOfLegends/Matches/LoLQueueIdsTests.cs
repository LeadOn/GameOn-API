// <copyright file="LoLQueueIdsTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Matches
{
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using Xunit;

    /// <summary>
    /// The queues filter of the LoL read routes.
    /// </summary>
    public class LoLQueueIdsTests
    {
        /// <summary>
        /// No filter, or only separators, means every queue.
        /// </summary>
        /// <param name="queues">Filter sent.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData(" , ,")]
        public void EmptyMeansEveryQueue(string? queues)
        {
            Assert.True(LoLQueueIds.TryParse(queues, out var ids));
            Assert.Null(ids);
        }

        /// <summary>
        /// Queue IDs are read, spaces around them allowed.
        /// </summary>
        [Fact]
        public void ReadsQueueIds()
        {
            Assert.True(LoLQueueIds.TryParse(" 420, 440 ,", out var ids));
            Assert.Equal(new[] { 420, 440 }, ids);
        }

        /// <summary>
        /// Anything else than a queue ID refuses the whole filter.
        /// </summary>
        /// <param name="queues">Filter sent.</param>
        [Theory]
        [InlineData("abc")]
        [InlineData("420,abc")]
        [InlineData("-420")]
        [InlineData("4.2")]
        [InlineData("99999999999")]
        public void RefusesWhatIsNotAQueueId(string queues)
        {
            Assert.False(LoLQueueIds.TryParse(queues, out var ids));
            Assert.Null(ids);
        }
    }
}
