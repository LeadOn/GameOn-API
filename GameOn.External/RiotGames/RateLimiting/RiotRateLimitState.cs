// <copyright file="RiotRateLimitState.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.RateLimiting
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Process-wide record of the Riot hosts that answered 429, and until when they are left alone. Registered as
    /// a singleton: the limits belong to the API key, per routing host (<c>europe.api…</c>, <c>euw1.api…</c>).
    /// </summary>
    public class RiotRateLimitState
    {
        private readonly object sync = new();

        private readonly Func<DateTime> clock;

        private readonly Dictionary<string, DateTime> blockedUntil = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of the <see cref="RiotRateLimitState"/> class, on the UTC clock.
        /// </summary>
        public RiotRateLimitState()
            : this(() => DateTime.UtcNow)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="RiotRateLimitState"/> class.
        /// </summary>
        /// <param name="clock">Current UTC time; tests drive it.</param>
        public RiotRateLimitState(Func<DateTime> clock)
        {
            this.clock = clock;
        }

        /// <summary>
        /// Gets how long a request to this host has to wait.
        /// </summary>
        /// <param name="host">Riot host.</param>
        /// <returns><see cref="TimeSpan.Zero"/> when the host is not blocked.</returns>
        public TimeSpan GetWait(string host)
        {
            lock (this.sync)
            {
                if (!this.blockedUntil.TryGetValue(host, out var until))
                {
                    return TimeSpan.Zero;
                }

                var wait = until - this.clock();
                return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
            }
        }

        /// <summary>
        /// Leaves a host alone for a while; a longer block already set is kept.
        /// </summary>
        /// <param name="host">Riot host.</param>
        /// <param name="delay">How long.</param>
        public void BlockFor(string host, TimeSpan delay)
        {
            lock (this.sync)
            {
                var until = this.clock() + delay;
                if (!this.blockedUntil.TryGetValue(host, out var current) || until > current)
                {
                    this.blockedUntil[host] = until;
                }
            }
        }
    }
}
