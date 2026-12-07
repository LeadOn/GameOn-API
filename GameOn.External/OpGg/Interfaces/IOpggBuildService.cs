// <copyright file="IOpggBuildService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.External.OpGg.Models;

    /// <summary>
    /// OP.GG's champion statistics: where a champion is played and what it builds there.
    /// </summary>
    public interface IOpggBuildService
    {
        /// <summary>
        /// Gets every position a champion is played at in ranked with what it builds there: several item paths and
        /// several rune pages per position.
        /// </summary>
        /// <param name="championKey">Numeric champion key.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The positions with games, most played first; empty when OP.GG does not know the champion.</returns>
        Task<IReadOnlyList<OpggPositionBuilds>> GetChampionBuilds(string championKey, CancellationToken cancellationToken);

        /// <summary>
        /// Gets every champion's main position in ranked, from the same cached list.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Numeric champion key to TOP, JUNGLE, MID, ADC or SUPPORT; empty when OP.GG does not answer.</returns>
        Task<IReadOnlyDictionary<string, string>> GetMainPositions(CancellationToken cancellationToken);
    }
}
