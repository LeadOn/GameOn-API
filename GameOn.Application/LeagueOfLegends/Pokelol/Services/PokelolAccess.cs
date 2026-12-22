// <copyright file="PokelolAccess.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Domain;

    /// <summary>
    /// Who may use PokeLoL once it is open (<see cref="PokelolOpening"/>): the players an admin allowed one by one
    /// (<see cref="Player.PokelolAccess"/>), to read it as much as to play it.
    /// </summary>
    public static class PokelolAccess
    {
        /// <summary>
        /// Why a request is refused, before anything is read.
        /// </summary>
        /// <param name="isOpen">Whether PokeLoL is open.</param>
        /// <param name="isAllowed">Whether the caller is a player with access.</param>
        /// <param name="isAdminPass">Whether the caller is an admin, on a route the admin space needs.</param>
        /// <returns>The code of the refusal, or null when the request goes on.</returns>
        public static string? Refusal(bool isOpen, bool isAllowed, bool isAdminPass)
        {
            if (!isOpen)
            {
                return PokelolErrorCodes.Closed;
            }

            return isAllowed || isAdminPass ? null : PokelolErrorCodes.NoAccess;
        }

        /// <summary>
        /// Gives access to a player or takes it back. Given again to someone who has it, it keeps its date.
        /// </summary>
        /// <param name="player">Player.</param>
        /// <param name="allowed">Whether they may use PokeLoL.</param>
        /// <param name="now">Current date (UTC).</param>
        public static void Set(Player player, bool allowed, DateTime now)
        {
            if (!allowed)
            {
                player.PokelolAccessSince = null;
            }
            else if (!player.PokelolAccess || player.PokelolAccessSince is null)
            {
                player.PokelolAccessSince = now;
            }

            player.PokelolAccess = allowed;
        }
    }
}
