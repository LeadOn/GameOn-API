// <copyright file="ValMatchTestData.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Valorant.Matches
{
    using GameOn.Domain;

    /// <summary>
    /// Small hand-built Valorant matches: participants, rounds, kills and round stats.
    /// </summary>
    internal static class ValMatchTestData
    {
        /// <summary>
        /// Team ID of the blue team.
        /// </summary>
        public const string Blue = "Blue";

        /// <summary>
        /// Team ID of the red team.
        /// </summary>
        public const string Red = "Red";

        /// <summary>
        /// Builds a participant.
        /// </summary>
        /// <param name="id">Participant ID.</param>
        /// <param name="puuid">Account PUUID.</param>
        /// <param name="team">Team ID.</param>
        /// <param name="win">Whether the participant won.</param>
        /// <returns>The participant.</returns>
        public static ValGameParticipant Participant(int id, string puuid, string? team, bool win = false)
        {
            return new ValGameParticipant { Id = id, MatchId = "match", Puuid = puuid, TeamId = team, Win = win };
        }

        /// <summary>
        /// Builds a round.
        /// </summary>
        /// <param name="number">Round number, from 0.</param>
        /// <param name="winningTeam">Team that won the round.</param>
        /// <returns>The round.</returns>
        public static ValGameRound Round(int number, string? winningTeam = null)
        {
            return new ValGameRound { MatchId = "match", RoundNumber = number, WinningTeam = winningTeam };
        }

        /// <summary>
        /// Builds a kill.
        /// </summary>
        /// <param name="round">Round number.</param>
        /// <param name="timeMs">Time in the round, in milliseconds.</param>
        /// <param name="killer">Killer PUUID, null for the world (spike, fall).</param>
        /// <param name="victim">Victim PUUID.</param>
        /// <returns>The kill.</returns>
        public static ValGameKill Kill(int round, int timeMs, string? killer, string? victim)
        {
            return new ValGameKill
            {
                MatchId = "match",
                RoundNumber = round,
                TimeInRoundMs = timeMs,
                TimeInMatchMs = (round * 100_000) + timeMs,
                KillerPuuid = killer,
                VictimPuuid = victim,
            };
        }

        /// <summary>
        /// Builds the stats of one player in one round.
        /// </summary>
        /// <param name="round">Round number.</param>
        /// <param name="puuid">Player PUUID.</param>
        /// <param name="loadout">Loadout value.</param>
        /// <param name="score">Combat score of the round.</param>
        /// <returns>The round stats.</returns>
        public static ValGameRoundPlayerStat RoundStat(int round, string puuid, int loadout = 0, int score = 0)
        {
            return new ValGameRoundPlayerStat { MatchId = "match", RoundNumber = round, Puuid = puuid, LoadoutValue = loadout, Score = score };
        }

        /// <summary>
        /// Builds rounds numbered from 0.
        /// </summary>
        /// <param name="count">Number of rounds.</param>
        /// <returns>The rounds.</returns>
        public static List<ValGameRound> Rounds(int count)
        {
            return Enumerable.Range(0, count).Select(n => Round(n)).ToList();
        }
    }
}
