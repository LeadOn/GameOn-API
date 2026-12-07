// <copyright file="IPokelolBaseKitProvider.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <summary>
    /// Gives champions their base build: the build currently most played at the role that fits their
    /// archetype, read on OP.GG. Best effort: without OP.GG, the archetype stays imposed and the first game
    /// that respects it fixes the build.
    /// </summary>
    public interface IPokelolBaseKitProvider
    {
        /// <summary>
        /// Fills the base build of the starters offered, the wheel results waiting for confirmation and the living
        /// champions that have none fixed yet.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="ctx">Engine context.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>True when a build was set.</returns>
        Task<bool> Fill(PokelolRunState run, PokelolContext ctx, CancellationToken cancellationToken);
    }
}
