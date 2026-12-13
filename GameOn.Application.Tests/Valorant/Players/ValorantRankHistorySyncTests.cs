// <copyright file="ValorantRankHistorySyncTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Valorant.Players
{
    using GameOn.Application.Valorant.Players.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// The pure parts of the HenrikDev MMR history sync: date parsing and the copy onto a participation.
    /// </summary>
    public class ValorantRankHistorySyncTests
    {
        /// <summary>
        /// HenrikDev dates are read as UTC: an offset is applied, a date without one is taken as UTC.
        /// </summary>
        /// <param name="rawDate">Raw date.</param>
        [Theory]
        [InlineData("2026-12-01T18:30:00Z")]
        [InlineData("2026-12-01T18:30:00.000Z")]
        [InlineData("2026-12-01T20:30:00+02:00")]
        [InlineData("2026-12-01T18:30:00")]
        public void ParsesDatesAsUtc(string rawDate)
        {
            var parsed = ValorantRankHistorySync.ParseUtcDate(rawDate);

            Assert.Equal(new DateTime(2026, 12, 1, 18, 30, 0, DateTimeKind.Utc), parsed);
            Assert.Equal(DateTimeKind.Utc, parsed.Kind);
        }

        /// <summary>
        /// A missing or unreadable date falls back on the current UTC time.
        /// </summary>
        /// <param name="rawDate">Raw date.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("   ")]
        [InlineData("not a date")]
        public void UnreadableDateIsNow(string? rawDate)
        {
            var before = DateTime.UtcNow;
            var parsed = ValorantRankHistorySync.ParseUtcDate(rawDate);
            var after = DateTime.UtcNow;

            Assert.Equal(DateTimeKind.Utc, parsed.Kind);
            Assert.InRange(parsed, before, after);
        }

        /// <summary>
        /// The participation gets the real RR change and the post-match rank.
        /// </summary>
        [Fact]
        public void ParticipantGetsTheRealChangeAndRank()
        {
            var participant = new ValGameParticipant { RrChange = 99 };
            var rank = new ValorantRankHistory { RrDelta = -4, LastChange = -22, TierId = 12, TierName = "Gold 1", RankedRating = 0 };

            ValorantRankHistorySync.ApplyToParticipant(participant, rank);

            Assert.Equal(-4, participant.RrChange);
            Assert.Equal(12, participant.PostGameTierId);
            Assert.Equal("Gold 1", participant.PostGameTierName);
            Assert.Equal(0, participant.PostGameRankedRating);
        }

        /// <summary>
        /// Without a real change, the participation falls back on the change Riot announced.
        /// </summary>
        [Fact]
        public void ParticipantFallsBackOnTheAnnouncedChange()
        {
            var participant = new ValGameParticipant();
            var rank = new ValorantRankHistory { RrDelta = null, LastChange = 18, TierId = 24, TierName = "Immortal 1", RankedRating = 40 };

            ValorantRankHistorySync.ApplyToParticipant(participant, rank);

            Assert.Equal(18, participant.RrChange);
            Assert.Equal(24, participant.PostGameTierId);
            Assert.Equal("Immortal 1", participant.PostGameTierName);
            Assert.Equal(40, participant.PostGameRankedRating);
        }
    }
}
