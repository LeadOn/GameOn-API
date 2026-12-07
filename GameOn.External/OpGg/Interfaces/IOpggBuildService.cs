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
    /// OP.GG's champion statistics: where a champion is played and its most played build.
    /// </summary>
    public interface IOpggBuildService
    {
        /// <summary>
        /// Gets the positions a champion is played at in ranked, most played first.
        /// </summary>
        /// <param name="championKey">Numeric champion key.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The positions, empty when OP.GG does not know the champion.</returns>
        Task<IReadOnlyList<OpggChampionRole>> GetChampionRoles(string championKey, CancellationToken cancellationToken);

        /// <summary>
        /// Gets every champion's main position in ranked, from the same cached list.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Numeric champion key to TOP, JUNGLE, MID, ADC or SUPPORT; empty when OP.GG does not answer.</returns>
        Task<IReadOnlyDictionary<string, string>> GetMainPositions(CancellationToken cancellationToken);

        /// <summary>
        /// Gets the most played build of a champion at a position.
        /// </summary>
        /// <param name="championKey">Numeric champion key.</param>
        /// <param name="position">TOP, JUNGLE, MID, ADC or SUPPORT.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The build, or null when OP.GG has none.</returns>
        Task<OpggChampionBuild?> GetChampionBuild(string championKey, string position, CancellationToken cancellationToken);
    }
}
