// <copyright file="IOpggSummonerService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.External.OpGg.Models;

    /// <summary>
    /// Reads a League of Legends account's past-season ranks, peaks and top champions from OP.GG.
    /// </summary>
    public interface IOpggSummonerService
    {
        /// <summary>
        /// Looks up an account by Riot ID on OP.GG.
        /// </summary>
        /// <param name="gameName">Riot ID game name (before <c>#</c>).</param>
        /// <param name="tagLine">Riot ID tag line (after <c>#</c>).</param>
        /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
        /// <returns>The profile, or null when OP.GG does not know the account.</returns>
        Task<OpggSummonerProfile?> GetSummonerProfile(string gameName, string tagLine, CancellationToken cancellationToken);
    }
}
