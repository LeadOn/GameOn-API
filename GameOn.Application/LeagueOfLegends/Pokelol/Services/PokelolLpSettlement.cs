// <copyright file="PokelolLpSettlement.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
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
        /// LP of several games, and a reading from another ranked season is never attributed across a reset.
        /// </summary>
        /// <param name="endedOn">When the game ended.</param>
        /// <param name="snapshots">The account's rank readings in the queue, in any order.</param>
        /// <param name="rankedGameEnds">When the account's ranked games of the queue ended, remakes excluded.</param>
        /// <param name="seasons">Optional season catalogue to keep snapshots inside the game's ranked season.</param>
        /// <returns>The rank, null when no reading is this game's alone.</returns>
        public static PokelolRank? RankAfter(
            DateTime endedOn,
            IEnumerable<LeagueOfLegendsRankHistory> snapshots,
            IEnumerable<DateTime> rankedGameEnds,
            IReadOnlyList<LoLSeason>? seasons = null)
        {
            var next = rankedGameEnds.Where(x => x > endedOn).Select(x => (DateTime?)x).Min();
            var gameRankedSeason = seasons is { Count: > 0 } ? LoLSeasonResolver.CurrentRankedSeason(seasons, endedOn) : null;
            var seasonById = seasons is { Count: > 0 } ? seasons.ToDictionary(x => x.Id) : null;

            var snapshot = snapshots
                .Where(x => x.CreatedOn >= endedOn
                    && (next is null || x.CreatedOn < next)
                    && (gameRankedSeason is null
                        || string.Equals(
                            LoLSeasonResolver.RankedSeasonOf(seasonById!, seasons!, x.SeasonId, x.CreatedOn),
                            gameRankedSeason,
                            StringComparison.Ordinal)))
                .OrderBy(x => x.CreatedOn)
                .LastOrDefault();
            return snapshot is null ? null : ToRank(snapshot);
        }

        /// <summary>
        /// Whether a ranked season reset occurred between the run's previous known rank and a game ending at
        /// <paramref name="gameEndedOn"/>.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="beforeGameNo">Optional game number to look strictly before (null for a new game being appended).</param>
        /// <param name="gameEndedOn">When the game ended (UTC).</param>
        /// <param name="seasons">Known seasons.</param>
        /// <returns>True when the run's current rank belongs to an earlier ranked season than the game.</returns>
        public static bool CrossedSeasonReset(
            PokelolRunState run,
            int? beforeGameNo,
            DateTime gameEndedOn,
            IReadOnlyList<LoLSeason> seasons)
        {
            if (seasons.Count == 0 || run.Rank is null)
            {
                return false;
            }

            var previousGame = run.Games
                .Where(g => (beforeGameNo is null || g.No < beforeGameNo.Value) && (g.RankAfter is not null || g.AbsAfter is not null))
                .OrderByDescending(g => g.No)
                .FirstOrDefault();

            var referenceDate = previousGame?.EndedOn ?? run.StartedOn;
            if (referenceDate is null)
            {
                return false;
            }

            var prevSeason = LoLSeasonResolver.CurrentRankedSeason(seasons, referenceDate.Value);
            var gameSeason = LoLSeasonResolver.CurrentRankedSeason(seasons, gameEndedOn);

            return prevSeason is not null
                && gameSeason is not null
                && !string.Equals(prevSeason, gameSeason, StringComparison.Ordinal);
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
