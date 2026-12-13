// <copyright file="IChampionMasteryService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Interfaces
{
    using GameOn.External.RiotGames.Models.DTOs;

    /// <summary>
    /// Riot's champion-mastery-v4.
    /// </summary>
    public interface IChampionMasteryService
    {
        /// <summary>
        /// Gets the mastery of every champion an account has played.
        /// </summary>
        /// <param name="puuid">The account's PUUID.</param>
        /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
        /// <returns>One entry per champion with points.</returns>
        Task<IReadOnlyList<ChampionMasteryDto>> GetChampionMasteries(string puuid, CancellationToken cancellationToken);
    }
}
