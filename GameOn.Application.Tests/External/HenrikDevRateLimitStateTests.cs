// <copyright file="HenrikDevRateLimitStateTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.External
{
    using GameOn.External.HenrikDev.RateLimiting;
    using Xunit;

    /// <summary>
    /// The HenrikDev quota, taken when a request leaves.
    /// </summary>
    public class HenrikDevRateLimitStateTests
    {
        private DateTime now = new(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// A burst gets as many places as the window has left, not one more, before any response came back.
        /// </summary>
        [Fact]
        public void BurstStopsAtTheRoomLeft()
        {
            var state = this.NewState();
            state.Report(2, TimeSpan.FromSeconds(40));

            Assert.Equal(TimeSpan.Zero, state.TryAcquire(0));
            Assert.Equal(TimeSpan.Zero, state.TryAcquire(0));
            Assert.Equal(TimeSpan.FromSeconds(40), state.TryAcquire(0));
        }

        /// <summary>
        /// Before any response, the default quota bounds a burst.
        /// </summary>
        [Fact]
        public void DefaultQuotaBeforeAnyResponse()
        {
            var state = this.NewState();

            for (var i = 0; i < HenrikDevRateLimitState.DefaultLimit; i++)
            {
                Assert.Equal(TimeSpan.Zero, state.TryAcquire(0));
            }

            Assert.Equal(HenrikDevRateLimitState.DefaultWindow, state.TryAcquire(0));
        }

        /// <summary>
        /// Background work leaves its reserve to the players, who may still use it.
        /// </summary>
        [Fact]
        public void LowPriorityLeavesTheReserve()
        {
            var state = this.NewState();
            state.Report(11, TimeSpan.FromSeconds(30));

            Assert.Equal(TimeSpan.Zero, state.TryAcquire(10));
            Assert.Equal(TimeSpan.FromSeconds(30), state.TryAcquire(10));
            Assert.Equal(TimeSpan.Zero, state.TryAcquire(0));
        }

        /// <summary>
        /// A late response of the same window cannot give back places taken since.
        /// </summary>
        [Fact]
        public void LateResponseGivesNothingBack()
        {
            var state = this.NewState();
            state.Report(3, TimeSpan.FromSeconds(30));
            state.TryAcquire(0);
            state.TryAcquire(0);
            state.TryAcquire(0);

            state.Report(2, TimeSpan.FromSeconds(29));

            Assert.NotEqual(TimeSpan.Zero, state.TryAcquire(0));
        }

        /// <summary>
        /// A response from a later window brings its own count.
        /// </summary>
        [Fact]
        public void LaterWindowReplacesTheCount()
        {
            var state = this.NewState();
            state.Report(0, TimeSpan.FromSeconds(10));
            Assert.NotEqual(TimeSpan.Zero, state.TryAcquire(0));

            state.Report(5, TimeSpan.FromSeconds(60));

            Assert.Equal(TimeSpan.Zero, state.TryAcquire(0));
        }

        /// <summary>
        /// Once the window ends, the quota is full again.
        /// </summary>
        [Fact]
        public void WindowEndRefillsTheQuota()
        {
            var state = this.NewState();
            state.Report(0, TimeSpan.FromSeconds(10));
            Assert.Equal(TimeSpan.FromSeconds(10), state.TryAcquire(0));

            this.now += TimeSpan.FromSeconds(10);

            Assert.Equal(TimeSpan.Zero, state.TryAcquire(0));
        }

        /// <summary>
        /// A block (429) holds every request back until it ends, places left or not.
        /// </summary>
        [Fact]
        public void BlockHoldsEveryRequest()
        {
            var state = this.NewState();
            state.Report(20, TimeSpan.FromSeconds(60));
            state.BlockFor(TimeSpan.FromSeconds(5));

            Assert.Equal(TimeSpan.FromSeconds(5), state.TryAcquire(0));

            this.now += TimeSpan.FromSeconds(5);

            Assert.Equal(TimeSpan.Zero, state.TryAcquire(0));
        }

        private HenrikDevRateLimitState NewState() => new(() => this.now);
    }
}
