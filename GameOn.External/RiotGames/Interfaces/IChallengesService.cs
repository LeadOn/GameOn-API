// <copyright file="IChallengesService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Interfaces
{
    using GameOn.External.RiotGames.Models.DTOs;

    /// <summary>
    /// Riot's challenges-v1.
    /// </summary>
    public interface IChallengesService
    {
        /// <summary>
        /// Gets an account's challenge points and the title it wears.
        /// </summary>
        /// <param name="puuid">The account's PUUID.</param>
        /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
        /// <returns>The player's challenge data, null when Riot has none.</returns>
        Task<ChallengePlayerDataDto?> GetPlayerData(string puuid, CancellationToken cancellationToken);
    }
}
