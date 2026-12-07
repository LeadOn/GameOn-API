// <copyright file="IDataDragonService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.DataDragon.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.External.DataDragon.Models;

    /// <summary>
    /// Riot's Data Dragon CDN: champions, items and runes of the current patch.
    /// </summary>
    public interface IDataDragonService
    {
        /// <summary>
        /// Gets the catalog of the current patch, in French. Cached process-wide.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The catalog.</returns>
        Task<DataDragonCatalog> GetCatalog(CancellationToken cancellationToken);
    }
}
