// <copyright file="NuzlolOpeningTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Nuzlol
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using Xunit;

    /// <summary>
    /// When NuzLoL is open, and which games a run takes once it opens again.
    /// </summary>
    public class NuzlolOpeningTests
    {
        private static readonly DateTime Opening = new DateTime(2027, 1, 10, 18, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Without a readable date it is closed, a mere "true" included: it says nothing of the games to leave out.
        /// </summary>
        /// <param name="value">The variable's value.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData("true")]
        [InlineData("1")]
        [InlineData("bientôt")]
        public void Without_a_date_it_is_closed(string? value)
        {
            Assert.Null(NuzlolOpening.Parse(value));
            Assert.False(NuzlolOpening.IsOpen(NuzlolOpening.Parse(value), Opening));
        }

        /// <summary>
        /// A date is UTC unless it carries an offset.
        /// </summary>
        /// <param name="value">The variable's value.</param>
        [Theory]
        [InlineData("2027-01-10T18:00:00Z")]
        [InlineData("2027-01-10T18:00:00")]
        [InlineData(" 2027-01-10T19:00:00+01:00 ")]
        public void A_date_is_read_as_utc(string value)
        {
            var parsed = NuzlolOpening.Parse(value);

            Assert.Equal(Opening, parsed);
            Assert.Equal(DateTimeKind.Utc, parsed!.Value.Kind);
        }

        /// <summary>
        /// A date still ahead opens it when it comes.
        /// </summary>
        [Fact]
        public void It_opens_at_its_date()
        {
            Assert.False(NuzlolOpening.IsOpen(Opening, Opening.AddSeconds(-1)));
            Assert.True(NuzlolOpening.IsOpen(Opening, Opening));
        }

        /// <summary>
        /// A run started before the closure takes no game that ended before the opening.
        /// </summary>
        [Fact]
        public void The_games_played_while_closed_are_left_out()
        {
            Assert.Equal(Opening, NuzlolOpening.GamesSince(Opening.AddDays(-40), null, Opening));
            Assert.Equal(Opening, NuzlolOpening.GamesSince(Opening.AddDays(-40), Opening.AddDays(-30), Opening));
        }

        /// <summary>
        /// A run started or taken back after the opening keeps its own date.
        /// </summary>
        [Fact]
        public void A_later_run_keeps_its_own_date()
        {
            var started = Opening.AddDays(2);

            Assert.Equal(started, NuzlolOpening.GamesSince(started, null, Opening));
            Assert.Equal(started.AddDays(1), NuzlolOpening.GamesSince(started, started.AddDays(1), Opening));
            Assert.Equal(started, NuzlolOpening.GamesSince(started, started.AddDays(-1), Opening));
        }
    }
}
