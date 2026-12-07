// <copyright file="IPokelolTraitProvider.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;

    /// <summary>
    /// What fusion eggs need to know about every champion: its main position (OP.GG) and its region (Riot's
    /// Universe site). Both are read from public pages and cached; either can be missing.
    /// </summary>
    public interface IPokelolTraitProvider
    {
        /// <summary>
        /// Gets every champion's position and region.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The traits, or null when neither source answers.</returns>
        Task<PokelolTraits?> Get(CancellationToken cancellationToken);
    }
}
