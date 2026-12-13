// <copyright file="IRefreshThrottle.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Players.Services
{
    /// <summary>
    /// Minimum delay between two refreshes of the same resource asked by a visitor. The refresh routes are
    /// anonymous on purpose (the fronts show a refresh button to every visitor), and the fronts call the API
    /// from their own server, so every visitor shares one IP: the delay is held per resource, not per caller.
    /// </summary>
    public interface IRefreshThrottle
    {
        /// <summary>
        /// Claims a refresh of a resource. The claim is recorded when it succeeds, before the refresh runs, so
        /// that simultaneous clicks do not all reach Riot.
        /// </summary>
        /// <param name="resource">Resource key, see <see cref="RefreshThrottle"/>.</param>
        /// <param name="cooldown">Minimum delay since the last successful claim of that resource.</param>
        /// <param name="now">Current time (UTC).</param>
        /// <returns>True when the refresh may run, false when the stored data must be served instead.</returns>
        bool TryClaim(string resource, TimeSpan cooldown, DateTime now);
    }
}
