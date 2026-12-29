// <copyright file="PokelolLpSettlement.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Domain;

    /// <summary>
    /// What decides the LP of a game counted before Riot gave them: when Riot is still worth asking, and which rank
    /// reading can be the game's own.
    /// </summary>
    public static class PokelolLpSettlement
    {
        /// <summary>
        /// Whether a run still has something to learn from Riot: new games while it is played, the LP of its last games
        /// once it ended or was set aside.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>True when refreshing its account serves it.</returns>
        public static bool NeedsRiot(PokelolRunState run)
            => PokelolEngine.IsLive(run) || run.Games.Any(g => g.LpPending);

        /// <summary>
        /// The rank a game left, when Riot's LP were never pinned on it: the last reading taken after it and before the
        /// account's next ranked game of the queue ended, whichever run that one counted for. A later reading holds the
        /// LP of several games.
        /// </summary>
        /// <param name="endedOn">When the game ended.</param>
        /// <param name="snapshots">The account's rank readings in the queue, in any order.</param>
        /// <param name="rankedGameEnds">When the account's ranked games of the queue ended, remakes excluded.</param>
        /// <returns>The rank, null when no reading is this game's alone.</returns>
        public static PokelolRank? RankAfter(DateTime endedOn, IEnumerable<LeagueOfLegendsRankHistory> snapshots, IEnumerable<DateTime> rankedGameEnds)
        {
            var next = rankedGameEnds.Where(x => x > endedOn).Select(x => (DateTime?)x).Min();
            var snapshot = snapshots
                .Where(x => x.CreatedOn >= endedOn && (next is null || x.CreatedOn < next))
                .OrderBy(x => x.CreatedOn)
                .LastOrDefault();
            return snapshot is null ? null : ToRank(snapshot);
        }

        /// <summary>
        /// Reads a rank snapshot as a run's rank.
        /// </summary>
        /// <param name="snapshot">Snapshot.</param>
        /// <returns>The rank.</returns>
        public static PokelolRank ToRank(LeagueOfLegendsRankHistory snapshot)
            => new PokelolRank { Tier = snapshot.Tier, Division = snapshot.Rank, Lp = snapshot.LeaguePoints };
    }
}
