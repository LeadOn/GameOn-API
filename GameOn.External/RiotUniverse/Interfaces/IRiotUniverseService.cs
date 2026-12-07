// <copyright file="IRiotUniverseService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotUniverse.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.External.RiotUniverse.Models;

    /// <summary>
    /// Riot's Universe site: the lore side of League, where each champion belongs to a region.
    /// </summary>
    public interface IRiotUniverseService
    {
        /// <summary>
        /// Gets the region of every champion, with the regions' French names.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The factions, or null when the site does not answer.</returns>
        Task<RiotUniverseFactions?> GetFactions(CancellationToken cancellationToken);
    }
}
