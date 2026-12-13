// <copyright file="LoLRankHistoryDeduplicator.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Services
{
    using GameOn.Domain;

    /// <summary>
    /// Keeps one rank snapshot per game played in a queue. A refresh stores a snapshot whenever the rank, the LP or
    /// the win/loss counters move, so several snapshots can describe the same game; one game moves either the wins
    /// or the losses, never both, which is what tells two games apart. Shared by Solo and Flex: their two
    /// copy-pasted loops had drifted, Flex requiring both counters to move and so dropping every streak.
    /// </summary>
    public static class LoLRankHistoryDeduplicator
    {
        /// <summary>
        /// Whether a snapshot is a new game compared with the last one kept.
        /// </summary>
        /// <param name="lastKept">Last snapshot kept, null when none is.</param>
        /// <param name="snapshot">Snapshot read next (older than <paramref name="lastKept"/>).</param>
        /// <returns>True when the snapshot is kept.</returns>
        public static bool IsNewGame(LeagueOfLegendsRankHistory? lastKept, LeagueOfLegendsRankHistory snapshot)
            => lastKept is null || lastKept.Wins != snapshot.Wins || lastKept.Losses != snapshot.Losses;

        /// <summary>
        /// Keeps one snapshot per game, newest first, and stops reading once <paramref name="limit"/> are kept: the
        /// history grows with every refresh, so it is read as a stream rather than loaded whole.
        /// </summary>
        /// <param name="newestFirst">One queue's snapshots, newest first.</param>
        /// <param name="limit">Most snapshots to keep.</param>
        /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
        /// <returns>The snapshots kept, newest first.</returns>
        public static async Task<List<LeagueOfLegendsRankHistory>> OnePerGame(IAsyncEnumerable<LeagueOfLegendsRankHistory> newestFirst, int limit, CancellationToken cancellationToken)
        {
            var kept = new List<LeagueOfLegendsRankHistory>();

            if (limit <= 0)
            {
                return kept;
            }

            await foreach (var snapshot in newestFirst.WithCancellation(cancellationToken))
            {
                if (IsNewGame(kept.Count > 0 ? kept[^1] : null, snapshot))
                {
                    kept.Add(snapshot);

                    if (kept.Count >= limit)
                    {
                        break;
                    }
                }
            }

            return kept;
        }
    }
}
