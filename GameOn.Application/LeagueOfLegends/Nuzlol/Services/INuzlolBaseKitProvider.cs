// <copyright file="INuzlolBaseKitProvider.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Services
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;

    /// <summary>
    /// Gives champions their base build: the build currently most played at the role that fits their
    /// archetype, read on OP.GG. Best effort: without OP.GG, the archetype stays imposed and the first game
    /// that respects it fixes the build.
    /// </summary>
    public interface INuzlolBaseKitProvider
    {
        /// <summary>
        /// Fills the base build of the starters offered, the wheel results waiting for confirmation and the living
        /// champions that have none fixed yet.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="ctx">Engine context.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>True when a build was set.</returns>
        Task<bool> Fill(NuzlolRunState run, NuzlolContext ctx, CancellationToken cancellationToken);
    }
}
