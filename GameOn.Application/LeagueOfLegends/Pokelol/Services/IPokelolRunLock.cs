// <copyright file="IPokelolRunLock.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    /// <summary>
    /// One lock per run: a run is a document read, changed and written back, so two writers (a click and the
    /// background sync) must never interleave on it.
    /// </summary>
    public interface IPokelolRunLock
    {
        /// <summary>
        /// Waits for the run's lock.
        /// </summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A handle that releases the lock when disposed.</returns>
        Task<IDisposable> Acquire(int runId, CancellationToken cancellationToken);
    }
}
