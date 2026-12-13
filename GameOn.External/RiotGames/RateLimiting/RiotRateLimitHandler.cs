// <copyright file="RiotRateLimitHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.RateLimiting
{
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Honours Riot's 429: the host is left alone for the <c>Retry-After</c> it asks for, so that a burst (an
    /// import, the crew refresh) stops instead of collecting more 429s, and a short wait is retried once.
    /// </summary>
    public class RiotRateLimitHandler : DelegatingHandler
    {
        /// <summary>
        /// Wait assumed when a 429 comes without <c>Retry-After</c> (Riot's service limits may omit it).
        /// </summary>
        public static readonly TimeSpan DefaultRetryAfter = TimeSpan.FromSeconds(10);

        /// <summary>
        /// Longest wait a request sits through before its one retry; beyond it, the 429 is answered as is.
        /// </summary>
        public static readonly TimeSpan MaxRetryWait = TimeSpan.FromSeconds(10);

        private readonly RiotRateLimitState state;

        /// <summary>
        /// Initializes a new instance of the <see cref="RiotRateLimitHandler"/> class.
        /// </summary>
        /// <param name="state">Shared state, injected.</param>
        public RiotRateLimitHandler(RiotRateLimitState state)
        {
            this.state = state;
        }

        /// <inheritdoc/>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var host = request.RequestUri?.Host ?? string.Empty;

            await this.WaitFor(host, cancellationToken);
            var response = await base.SendAsync(request, cancellationToken);

            if (response.StatusCode != HttpStatusCode.TooManyRequests)
            {
                return response;
            }

            var retryAfter = response.Headers.RetryAfter?.Delta
                ?? response.Headers.RetryAfter?.Date?.Subtract(DateTimeOffset.UtcNow)
                ?? DefaultRetryAfter;
            this.state.BlockFor(host, retryAfter);

            // Only GETs go to Riot, so the request may leave again as it is.
            if (retryAfter > MaxRetryWait || request.Method != HttpMethod.Get)
            {
                return response;
            }

            response.Dispose();
            await this.WaitFor(host, cancellationToken);
            return await base.SendAsync(request, cancellationToken);
        }

        private async Task WaitFor(string host, CancellationToken cancellationToken)
        {
            // Looped because another request may push the block further while this one waits.
            for (var wait = this.state.GetWait(host); wait > TimeSpan.Zero; wait = this.state.GetWait(host))
            {
                await Task.Delay(wait, cancellationToken);
            }
        }
    }
}
