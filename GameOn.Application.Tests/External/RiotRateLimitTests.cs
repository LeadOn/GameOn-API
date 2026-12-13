// <copyright file="RiotRateLimitTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.External
{
    using System.Net;
    using System.Net.Http.Headers;
    using GameOn.External.RiotGames.RateLimiting;
    using Xunit;

    /// <summary>
    /// Riot's 429: the host is left alone for its Retry-After, a short wait is retried once.
    /// </summary>
    public class RiotRateLimitTests
    {
        private const string Europe = "europe.api.riotgames.com";

        private DateTime now = new(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// A block holds its host only, until it ends.
        /// </summary>
        [Fact]
        public void BlockHoldsItsHostOnly()
        {
            var state = new RiotRateLimitState(() => this.now);
            state.BlockFor(Europe, TimeSpan.FromSeconds(5));

            Assert.Equal(TimeSpan.FromSeconds(5), state.GetWait("EUROPE.api.riotgames.com"));
            Assert.Equal(TimeSpan.Zero, state.GetWait("euw1.api.riotgames.com"));

            this.now += TimeSpan.FromSeconds(5);

            Assert.Equal(TimeSpan.Zero, state.GetWait(Europe));
        }

        /// <summary>
        /// A shorter block does not cut a longer one.
        /// </summary>
        [Fact]
        public void LongerBlockIsKept()
        {
            var state = new RiotRateLimitState(() => this.now);
            state.BlockFor(Europe, TimeSpan.FromSeconds(30));
            state.BlockFor(Europe, TimeSpan.FromSeconds(2));

            Assert.Equal(TimeSpan.FromSeconds(30), state.GetWait(Europe));
        }

        /// <summary>
        /// A 429 with a short Retry-After is retried once and answers the retry.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ShortWaitIsRetriedOnce()
        {
            var inner = new Answers(TooMany(TimeSpan.Zero), new HttpResponseMessage(HttpStatusCode.OK));

            var response = await Send(new RiotRateLimitState(), inner);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(2, inner.Calls);
        }

        /// <summary>
        /// A long Retry-After is not waited for: the 429 is answered and the host blocked for the others.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task LongWaitAnswersTheTooManyAndBlocksTheHost()
        {
            var state = new RiotRateLimitState();
            var inner = new Answers(TooMany(TimeSpan.FromMinutes(2)));

            var response = await Send(state, inner);

            Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
            Assert.Equal(1, inner.Calls);
            Assert.True(state.GetWait(Europe) > TimeSpan.FromSeconds(100));
        }

        /// <summary>
        /// A retry that hits a 429 again is answered as is, not retried a second time.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RetriesOnlyOnce()
        {
            var inner = new Answers(TooMany(TimeSpan.Zero), TooMany(TimeSpan.Zero), new HttpResponseMessage(HttpStatusCode.OK));

            var response = await Send(new RiotRateLimitState(), inner);

            Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
            Assert.Equal(2, inner.Calls);
        }

        private static HttpResponseMessage TooMany(TimeSpan retryAfter)
        {
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(retryAfter);
            return response;
        }

        private static async Task<HttpResponseMessage> Send(RiotRateLimitState state, HttpMessageHandler inner)
        {
            using var invoker = new HttpMessageInvoker(new RiotRateLimitHandler(state) { InnerHandler = inner });
            return await invoker.SendAsync(new HttpRequestMessage(HttpMethod.Get, $"https://{Europe}/lol/match/v5/matches/EUW1_1"), CancellationToken.None);
        }

        private sealed class Answers : HttpMessageHandler
        {
            private readonly Queue<HttpResponseMessage> responses;

            public Answers(params HttpResponseMessage[] responses)
            {
                this.responses = new Queue<HttpResponseMessage>(responses);
            }

            public int Calls { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                this.Calls++;
                return Task.FromResult(this.responses.Dequeue());
            }
        }
    }
}
