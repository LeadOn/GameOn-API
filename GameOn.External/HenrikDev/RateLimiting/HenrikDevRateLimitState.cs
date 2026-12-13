// <copyright file="HenrikDevRateLimitState.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.HenrikDev.RateLimiting
{
    using System;

    /// <summary>
    /// Process-wide view of the HenrikDev quota. Registered as a singleton: the bucket belongs to the API key,
    /// not to a request, so the background refresh and a player's manual refresh have to see the same one.
    /// A request takes its place when it leaves (<see cref="TryAcquire"/>), not when its answer comes back:
    /// otherwise every request in flight saw the same room left and a burst overran the quota.
    /// </summary>
    public class HenrikDevRateLimitState
    {
        /// <summary>
        /// Requests per window of a HenrikDev key, assumed until a response tells the real count.
        /// </summary>
        public const int DefaultLimit = 30;

        /// <summary>
        /// Length of a window, assumed until a response tells when the current one ends.
        /// </summary>
        public static readonly TimeSpan DefaultWindow = TimeSpan.FromSeconds(60);

        // Two responses of one window announce its end a second or so apart (the header is rounded).
        private static readonly TimeSpan SameWindowTolerance = TimeSpan.FromSeconds(2);

        private readonly object sync = new();

        private readonly Func<DateTime> clock;

        private DateTime blockedUntil = DateTime.MinValue;

        private int remaining;

        private DateTime windowResetsAt = DateTime.MinValue;

        /// <summary>
        /// Initializes a new instance of the <see cref="HenrikDevRateLimitState"/> class, on the UTC clock.
        /// </summary>
        public HenrikDevRateLimitState()
            : this(() => DateTime.UtcNow)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HenrikDevRateLimitState"/> class.
        /// </summary>
        /// <param name="clock">Current UTC time; tests drive it.</param>
        public HenrikDevRateLimitState(Func<DateTime> clock)
        {
            this.clock = clock;
        }

        /// <summary>
        /// Takes a place in the current window, or says how long to wait before asking again.
        /// </summary>
        /// <param name="reserve">Places left to other callers: 0 for a player's request, more for background work.</param>
        /// <returns><see cref="TimeSpan.Zero"/> when the place is taken, else the wait.</returns>
        public TimeSpan TryAcquire(int reserve)
        {
            lock (this.sync)
            {
                var now = this.clock();
                var blocked = this.blockedUntil - now;
                if (blocked > TimeSpan.Zero)
                {
                    return blocked;
                }

                // The window ended: assume a full one until a response says otherwise.
                if (this.windowResetsAt <= now)
                {
                    this.remaining = DefaultLimit;
                    this.windowResetsAt = now + DefaultWindow;
                }

                if (this.remaining <= reserve)
                {
                    return this.windowResetsAt - now;
                }

                this.remaining--;
                return TimeSpan.Zero;
            }
        }

        /// <summary>
        /// Records what a response says of the quota.
        /// </summary>
        /// <param name="remainingRequests">Requests left in the window, null when the header is missing.</param>
        /// <param name="reset">Time until the window ends.</param>
        public void Report(int? remainingRequests, TimeSpan reset)
        {
            if (remainingRequests is not { } reported)
            {
                return;
            }

            lock (this.sync)
            {
                var resetsAt = this.clock() + reset;

                // A later window than the one counted here: its count replaces ours. In the same window, the lower
                // count wins, so that a late response cannot give back places that requests since then have taken.
                if (resetsAt > this.windowResetsAt + SameWindowTolerance)
                {
                    this.remaining = reported;
                    this.windowResetsAt = resetsAt;
                }
                else
                {
                    this.remaining = Math.Min(this.remaining, reported);
                }
            }
        }

        /// <summary>
        /// Holds every request back for a while (a 429, or a window used up).
        /// </summary>
        /// <param name="delay">How long.</param>
        public void BlockFor(TimeSpan delay)
        {
            lock (this.sync)
            {
                var until = this.clock() + delay;
                if (until > this.blockedUntil)
                {
                    this.blockedUntil = until;
                }
            }
        }
    }
}
