// <copyright file="LoLRankHistoryDeduplicatorTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Summoners
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// One rank snapshot per game, for Solo and Flex alike.
    /// </summary>
    public class LoLRankHistoryDeduplicatorTests
    {
        /// <summary>
        /// A win streak keeps one snapshot per win: only one counter moves at a time (the Flex bug dropped them).
        /// </summary>
        /// <returns>A <see cref="Task"/>.</returns>
        [Fact]
        public async Task WinStreakKeepsEveryGame()
        {
            // Newest first: three wins in a row, then a loss.
            var history = Snapshots((13, 5), (12, 5), (11, 5), (10, 5), (10, 4));

            var kept = await LoLRankHistoryDeduplicator.OnePerGame(history.ToAsyncEnumerable(), 50, CancellationToken.None);

            Assert.Equal(new[] { 1, 2, 3, 4, 5 }, kept.Select(x => x.Id));
        }

        /// <summary>
        /// Several snapshots of the same game (an LP or rank move with unchanged counters) keep the newest only.
        /// </summary>
        /// <returns>A <see cref="Task"/>.</returns>
        [Fact]
        public async Task SameGameKeepsTheNewestSnapshot()
        {
            var history = Snapshots((11, 5), (11, 5), (10, 5), (10, 5), (10, 5));

            var kept = await LoLRankHistoryDeduplicator.OnePerGame(history.ToAsyncEnumerable(), 50, CancellationToken.None);

            Assert.Equal(new[] { 1, 3 }, kept.Select(x => x.Id));
        }

        /// <summary>
        /// The limit counts games kept, not snapshots read, and reading stops once it is reached.
        /// </summary>
        /// <returns>A <see cref="Task"/>.</returns>
        [Fact]
        public async Task StopsAtTheLimit()
        {
            var read = 0;
            var history = Snapshots((13, 5), (13, 5), (12, 5), (11, 5), (10, 5));

            var kept = await LoLRankHistoryDeduplicator.OnePerGame(Counting(history, () => read++), 2, CancellationToken.None);

            Assert.Equal(new[] { 1, 3 }, kept.Select(x => x.Id));
            Assert.Equal(3, read);
        }

        /// <summary>
        /// A limit of zero or below keeps nothing, like the Take it replaces.
        /// </summary>
        /// <param name="limit">Limit asked.</param>
        /// <returns>A <see cref="Task"/>.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public async Task NonPositiveLimitKeepsNothing(int limit)
        {
            var kept = await LoLRankHistoryDeduplicator.OnePerGame(Snapshots((1, 0)).ToAsyncEnumerable(), limit, CancellationToken.None);

            Assert.Empty(kept);
        }

        private static List<LeagueOfLegendsRankHistory> Snapshots(params (int Wins, int Losses)[] counters)
            => counters.Select((c, i) => new LeagueOfLegendsRankHistory { Id = i + 1, Wins = c.Wins, Losses = c.Losses }).ToList();

        private static async IAsyncEnumerable<LeagueOfLegendsRankHistory> Counting(IEnumerable<LeagueOfLegendsRankHistory> source, Action onRead)
        {
            foreach (var item in source)
            {
                onRead();
                await Task.Yield();
                yield return item;
            }
        }
    }
}
