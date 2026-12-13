// <copyright file="RefreshThrottle.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Players.Services
{
    /// <summary>
    /// In-memory refresh delays. Valid as long as the API runs as a single instance, like the coach queue.
    /// </summary>
    public class RefreshThrottle : IRefreshThrottle
    {
        /// <summary>
        /// Key of the League of Legends crew refresh.
        /// </summary>
        public const string LoLCrew = "lol:crew";

        /// <summary>
        /// Key of the Valorant crew refresh.
        /// </summary>
        public const string ValorantCrew = "val:crew";

        /// <summary>
        /// Minimum delay between two refreshes of the whole crew (every account, one game).
        /// </summary>
        public static readonly TimeSpan CrewCooldown = TimeSpan.FromMinutes(5);

        /// <summary>
        /// Minimum delay between two refreshes of one account (one game).
        /// </summary>
        public static readonly TimeSpan PlayerCooldown = TimeSpan.FromMinutes(2);

        private readonly Dictionary<string, DateTime> lastClaims = new Dictionary<string, DateTime>();

        /// <summary>
        /// Key of the League of Legends refresh of one account.
        /// </summary>
        /// <param name="playerId">Player ID.</param>
        /// <returns>Resource key.</returns>
        public static string LoLPlayer(int playerId) => $"lol:player:{playerId}";

        /// <summary>
        /// Key of the League of Legends games import that reading an account's game list triggers. Apart from
        /// <see cref="LoLPlayer"/>: opening a profile must not hold back its refresh button, which also reads the rank.
        /// </summary>
        /// <param name="playerId">Player ID.</param>
        /// <returns>Resource key.</returns>
        public static string LoLGames(int playerId) => $"lol:games:{playerId}";

        /// <summary>
        /// Key of the Valorant refresh of one account.
        /// </summary>
        /// <param name="playerId">Player ID.</param>
        /// <returns>Resource key.</returns>
        public static string ValorantPlayer(int playerId) => $"val:player:{playerId}";

        /// <inheritdoc/>
        public bool TryClaim(string resource, TimeSpan cooldown, DateTime now)
        {
            // One entry per account ever refreshed by a visitor since the start, plus the two crews.
            lock (this.lastClaims)
            {
                if (this.lastClaims.TryGetValue(resource, out var last) && now - last < cooldown)
                {
                    return false;
                }

                this.lastClaims[resource] = now;
                return true;
            }
        }
    }
}
