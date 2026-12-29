// <copyright file="LoLGameRankChangeCalculator.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Services
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Domain;

    /// <summary>
    /// Pins league point changes on individual ranked games. Riot exposes no per-game LP: match-v5 knows
    /// nothing about ranks and league-v4 only gives the current reading, which the rank refresh stores
    /// as <see cref="LeagueOfLegendsRankHistory"/> snapshots. Two consecutive snapshots of a queue whose
    /// win + loss counters are one game apart bracket exactly one game, and their LP difference is that
    /// game's. Everything else (several games between two snapshots, a season reset, a counter that
    /// disagrees with the game's result) is left unattributed rather than guessed: a missing value is
    /// harmless on a match card, a wrong one is not.
    /// </summary>
    public static class LoLGameRankChangeCalculator
    {
        /// <summary>
        /// The largest LP loss a client reading may claim for one game.
        /// </summary>
        public const int MaxClientReportChange = 100;

        /// <summary>
        /// The largest LP gain a client reading may claim for one win: high enough to cover Ranked Rush /
        /// high-MMR division or tier skips (up to 500 LP) while still refusing forged jumps.
        /// </summary>
        public const int MaxClientReportWinChange = 500;

        /// <summary>
        /// The two ranked queues, keyed by their match-v5 queue ID. league-v4 names the same queues with
        /// its own strings, the two Riot APIs share no identifier.
        /// </summary>
        public static readonly IReadOnlyDictionary<int, string> RankedQueueTypes = new Dictionary<int, string>
        {
            { 420, "RANKED_SOLO_5x5" },
            { 440, "RANKED_FLEX_SR" },
        };

        /// <summary>
        /// Pins LP changes on the games of one player in one ranked queue.
        /// </summary>
        /// <param name="snapshots">The player's rank snapshots for that queue, in any order.</param>
        /// <param name="games">The player's games in the matching match-v5 queue, remakes excluded: a
        /// remake never moves the win/loss counters of the players who stayed.</param>
        /// <returns>The LP change of every game that could be pinned, keyed by match ID. The
        /// participant ID is left for the caller to set.</returns>
        public static Dictionary<string, LoLGameParticipantRankChange> Compute(
            IEnumerable<LeagueOfLegendsRankHistory> snapshots,
            IEnumerable<(string MatchId, DateTime GameEnd, bool Win)> games)
        {
            var result = new Dictionary<string, LoLGameParticipantRankChange>();
            var orderedSnapshots = snapshots.OrderBy(x => x.CreatedOn).ThenBy(x => x.Id).ToList();
            var orderedGames = games.OrderBy(x => x.GameEnd).ToList();

            for (var i = 1; i < orderedSnapshots.Count; i++)
            {
                var before = orderedSnapshots[i - 1];
                var after = orderedSnapshots[i];
                var winsGained = after.Wins - before.Wins;
                var lossesGained = after.Losses - before.Losses;

                // Exactly one game on Riot's counters. More than one and the LP difference is a sum that
                // can't be split fairly; a negative difference is a season reset.
                if (!(winsGained == 1 && lossesGained == 0) && !(winsGained == 0 && lossesGained == 1))
                {
                    continue;
                }

                // Exactly one game on our side too. The snapshot is only written once league-v4 has moved,
                // so the game it reflects ended after the previous snapshot and before this one. Two
                // candidates means one of them isn't the one Riot counted, and there's no telling which.
                var candidates = orderedGames
                    .Where(x => x.GameEnd > before.CreatedOn && x.GameEnd <= after.CreatedOn)
                    .ToList();

                if (candidates.Count != 1)
                {
                    continue;
                }

                var game = candidates[0];

                if (game.Win != (winsGained == 1))
                {
                    continue;
                }

                var change = Pin(
                    (before.Tier, before.Rank, before.LeaguePoints),
                    (after.Tier, after.Rank, after.LeaguePoints),
                    game.Win);

                if (change is not null)
                {
                    result[game.MatchId] = change;
                }
            }

            return result;
        }

        /// <summary>
        /// Pins the LP change of one game from the rank reading its player's League client took on each
        /// side of it. The same checks as between two snapshots apply: exactly one game on the counters,
        /// the right one for the result, and LP moving the way the result says.
        /// </summary>
        /// <param name="report">The client's reading.</param>
        /// <param name="win">Whether the player won the game, as match-v5 says.</param>
        /// <returns>The LP change, or null when the reading does not hold together. The participant ID is
        /// left for the caller to set.</returns>
        public static LoLGameParticipantRankChange? FromClientReport(LoLGameClientRankReport report, bool win)
        {
            var winsGained = report.WinsAfter - report.WinsBefore;
            var lossesGained = report.LossesAfter - report.LossesBefore;

            if (win ? (winsGained != 1 || lossesGained != 0) : (winsGained != 0 || lossesGained != 1))
            {
                return null;
            }

            var change = Pin(
                (report.TierBefore, report.RankBefore, report.LeaguePointsBefore),
                (report.TierAfter, report.RankAfter, report.LeaguePointsAfter),
                win);

            // The reading is the player's word: a change no single game can make is not taken from it.
            var maxChange = win ? MaxClientReportWinChange : MaxClientReportChange;
            return change is not null && Math.Abs(change.LeaguePointsChange) <= maxChange ? change : null;
        }

        private static LoLGameParticipantRankChange? Pin(
            (string Tier, string Rank, int LeaguePoints) before,
            (string Tier, string Rank, int LeaguePoints) after,
            bool win)
        {
            var normalizedBefore = LoLRankScaleCalculator.NormalizedLp(before.Tier, before.Rank, before.LeaguePoints);
            var normalizedAfter = LoLRankScaleCalculator.NormalizedLp(after.Tier, after.Rank, after.LeaguePoints);

            if (normalizedBefore is null || normalizedAfter is null)
            {
                return null;
            }

            var change = normalizedAfter.Value - normalizedBefore.Value;

            // A win always earns LP, and a loss never does (it can cost nothing at 0 LP, when demotion
            // protection holds). The other way around, something else moved the LP within the same
            // window -- a champion select dodge, decay -- and the difference isn't the game's alone.
            if (win ? change <= 0 : change > 0)
            {
                return null;
            }

            return new LoLGameParticipantRankChange
            {
                LeaguePointsChange = change,
                TierBefore = before.Tier,
                RankBefore = before.Rank,
                LeaguePointsBefore = before.LeaguePoints,
                TierAfter = after.Tier,
                RankAfter = after.Rank,
                LeaguePointsAfter = after.LeaguePoints,
            };
        }
    }
}
