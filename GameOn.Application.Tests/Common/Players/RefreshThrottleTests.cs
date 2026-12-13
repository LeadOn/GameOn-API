// <copyright file="RefreshThrottleTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Common.Players
{
    using GameOn.Application.Common.Players.Services;
    using Xunit;

    /// <summary>
    /// The minimum delay between two refreshes of the same resource asked by a visitor.
    /// </summary>
    public class RefreshThrottleTests
    {
        private static readonly DateTime Start = new DateTime(2026, 12, 13, 20, 0, 0, DateTimeKind.Utc);

        private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(2);

        /// <summary>
        /// The first refresh of a resource always runs.
        /// </summary>
        [Fact]
        public void FirstClaimRuns()
        {
            Assert.True(new RefreshThrottle().TryClaim(RefreshThrottle.LoLPlayer(1), Cooldown, Start));
        }

        /// <summary>
        /// A second refresh within the delay serves the stored data, one after it runs again.
        /// </summary>
        /// <param name="elapsedSeconds">Seconds since the first refresh.</param>
        /// <param name="expected">Whether the second refresh runs.</param>
        [Theory]
        [InlineData(0, false)]
        [InlineData(119, false)]
        [InlineData(120, true)]
        [InlineData(600, true)]
        public void SecondClaimWaitsForTheDelay(int elapsedSeconds, bool expected)
        {
            var throttle = new RefreshThrottle();
            throttle.TryClaim(RefreshThrottle.LoLPlayer(1), Cooldown, Start);

            Assert.Equal(expected, throttle.TryClaim(RefreshThrottle.LoLPlayer(1), Cooldown, Start.AddSeconds(elapsedSeconds)));
        }

        /// <summary>
        /// A refused claim does not push the delay back: it counts from the last refresh that ran.
        /// </summary>
        [Fact]
        public void RefusedClaimDoesNotExtendTheDelay()
        {
            var throttle = new RefreshThrottle();
            throttle.TryClaim(RefreshThrottle.LoLPlayer(1), Cooldown, Start);

            Assert.False(throttle.TryClaim(RefreshThrottle.LoLPlayer(1), Cooldown, Start.AddSeconds(90)));
            Assert.True(throttle.TryClaim(RefreshThrottle.LoLPlayer(1), Cooldown, Start.AddSeconds(120)));
        }

        /// <summary>
        /// Each resource has its own delay: another account, the other game or the crew are not held back.
        /// </summary>
        [Fact]
        public void ResourcesAreIndependent()
        {
            var throttle = new RefreshThrottle();
            throttle.TryClaim(RefreshThrottle.LoLPlayer(1), Cooldown, Start);

            Assert.True(throttle.TryClaim(RefreshThrottle.LoLPlayer(2), Cooldown, Start));
            Assert.True(throttle.TryClaim(RefreshThrottle.LoLGames(1), Cooldown, Start));
            Assert.True(throttle.TryClaim(RefreshThrottle.ValorantPlayer(1), Cooldown, Start));
            Assert.True(throttle.TryClaim(RefreshThrottle.LoLCrew, RefreshThrottle.CrewCooldown, Start));
            Assert.False(throttle.TryClaim(RefreshThrottle.LoLCrew, RefreshThrottle.CrewCooldown, Start.AddMinutes(4)));
        }
    }
}
