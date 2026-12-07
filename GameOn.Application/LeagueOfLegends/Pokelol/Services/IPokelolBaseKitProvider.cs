// <copyright file="IPokelolBaseKitProvider.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;

    /// <summary>
    /// Gives champions their base build: one drawn, from the run's seed, among every build OP.GG shows the champion
    /// played with (each position it is really played at, several item paths and keystones per position); the
    /// archetype is read from the items. A build is guaranteed BEFORE the first game without OP.GG: drawn from the
    /// last list read, or the snapshot shipped with the API (every champion), or at worst the archetype alone; OP.GG
    /// replaces it while the champion has not played.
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

        /// <summary>
        /// Gives every champion a build at once, without the network (memorised builds only).
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="ctx">Engine context.</param>
        /// <returns>True when a build was set.</returns>
        bool Ensure(PokelolRunState run, PokelolContext ctx);

        /// <summary>
        /// Draws the build a capricious champion insists on (<see cref="PokelolBuildPool.WhimDraw"/>), from memorised
        /// builds only.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="champion">Capricious champion.</param>
        /// <param name="archetype">Archetype of the whim.</param>
        /// <param name="seed">Seed text.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>The build, or null when none of that archetype is known.</returns>
        PokelolKit? WhimKit(PokelolRunState run, PokelolChampion champion, string archetype, string seed, DataDragonCatalog catalog);
    }
}
