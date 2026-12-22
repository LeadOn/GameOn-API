// <copyright file="INuzlolSkinValueProvider.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Services
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.External.DataDragon.Models;

    /// <summary>
    /// What the skins are worth.
    /// </summary>
    public interface INuzlolSkinValueProvider
    {
        /// <summary>
        /// The value of every skin of the catalogue: the list shipped with the API, completed from CommunityDragon for the
        /// skins released since. Never fails: a skin nobody could value counts as a plain one.
        /// </summary>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The values.</returns>
        Task<NuzlolSkinValues> Get(DataDragonCatalog catalog, CancellationToken cancellationToken);
    }
}
