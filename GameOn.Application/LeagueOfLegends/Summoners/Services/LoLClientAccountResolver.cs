// <copyright file="LoLClientAccountResolver.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Services
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// Finds which of a player's accounts the League client is signed in on. The client knows its account
    /// by its raw PUUID (a 36-character UUID), while GameOn! stores the PUUID Riot's web API serves,
    /// encrypted per API key (78 characters): the two never compare equal. The Riot ID is what both sides
    /// share, as the custom game import already relies on, so it decides; the PUUID still matches an
    /// account that was stored with the client's own form.
    /// </summary>
    public static class LoLClientAccountResolver
    {
        /// <summary>
        /// Returns the player's main or one of its smurfs that the client is signed in on, or null.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="playerId">The signed-in player.</param>
        /// <param name="puuid">The client's PUUID, if sent.</param>
        /// <param name="riotId">The client's Riot ID ("Name#TAG"), if sent.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The account, untracked, or null.</returns>
        public static async Task<Player?> Resolve(IApplicationDbContext context, int playerId, string? puuid, string? riotId, CancellationToken cancellationToken)
        {
            // A player's own accounts are a handful: they are compared in memory.
            var accounts = await context.Players
                .AsNoTracking()
                .Where(x => x.Id == playerId || x.PrimaryPlayerId == playerId)
                .ToListAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(puuid))
            {
                var byPuuid = accounts.FirstOrDefault(x => x.RiotGamesPUUID == puuid);
                if (byPuuid is not null)
                {
                    return byPuuid;
                }
            }

            var (name, tag) = SplitRiotId(riotId);
            if (name is null || tag is null)
            {
                return null;
            }

            return accounts.FirstOrDefault(x =>
                string.Equals(x.RiotGamesNickname?.Trim(), name, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.RiotGamesTagLine?.Trim(), tag, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Splits "Name#TAG" on its last '#'.
        /// </summary>
        /// <param name="riotId">The Riot ID.</param>
        /// <returns>Name and tag, or nulls when malformed.</returns>
        public static (string? Name, string? Tag) SplitRiotId(string? riotId)
        {
            var index = riotId?.LastIndexOf('#') ?? -1;
            if (riotId is null || index < 0)
            {
                return (null, null);
            }

            var name = riotId[..index].Trim();
            var tag = riotId[(index + 1)..].Trim();
            return name.Length == 0 || tag.Length == 0 ? (null, null) : (name, tag);
        }
    }
}
