// <copyright file="PokelolRunLock.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using System.Collections.Concurrent;

    /// <summary>
    /// In-memory run locks. Valid as long as the API runs as a single instance, like the coach queue.
    /// </summary>
    public class PokelolRunLock : IPokelolRunLock
    {
        private readonly ConcurrentDictionary<int, SemaphoreSlim> locks = new ConcurrentDictionary<int, SemaphoreSlim>();

        /// <inheritdoc/>
        public async Task<IDisposable> Acquire(int runId, CancellationToken cancellationToken)
        {
            // Semaphores are never removed: one per run ever touched since the start, a few hundred bytes each.
            var semaphore = this.locks.GetOrAdd(runId, _ => new SemaphoreSlim(1, 1));
            await semaphore.WaitAsync(cancellationToken);
            return new Releaser(semaphore);
        }

        private sealed class Releaser : IDisposable
        {
            private SemaphoreSlim? semaphore;

            public Releaser(SemaphoreSlim semaphore)
            {
                this.semaphore = semaphore;
            }

            public void Dispose()
            {
                Interlocked.Exchange(ref this.semaphore, null)?.Release();
            }
        }
    }
}
