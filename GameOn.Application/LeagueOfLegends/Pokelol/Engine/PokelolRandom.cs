// <copyright file="PokelolRandom.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    /// <summary>
    /// Deterministic draws: the same text always gives the same number. Drops, departures and drop skins are
    /// seeded on the game, so the in-game announcement and the end-of-game engine land on the same result.
    /// Bit for bit the PokeLoL desktop app's hash01 (FNV-1a then xorshift).
    /// </summary>
    public static class PokelolRandom
    {
        /// <summary>
        /// Deterministic number in [0, 1) from a text.
        /// </summary>
        /// <param name="text">Seed text.</param>
        /// <returns>A number in [0, 1).</returns>
        public static double Hash01(string text)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (var ch in text)
                {
                    h ^= ch;
                    h *= 16777619;
                }

                h ^= h << 13;
                h ^= h >> 17;
                h ^= h << 5;
                return (h % 1000000) / 1000000.0;
            }
        }

        /// <summary>
        /// Whether the n-th kill on a champion in a game drops it.
        /// </summary>
        /// <param name="gameId">Riot game ID.</param>
        /// <param name="championKey">Numeric champion key.</param>
        /// <param name="n">Kill number on that champion, from 1.</param>
        /// <param name="chance">Drop chance, in percent.</param>
        /// <returns>True when the kill drops the champion.</returns>
        public static bool KillDropRoll(string gameId, string championKey, int n, double chance)
            => chance > 0 && Hash01($"drop:{gameId}:{championKey}:{n}") * 100 < chance;
    }
}
