// <copyright file="PokelolPlayers.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.Common.Players.Queries.GetConnectedPlayer;
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs;
    using GameOn.Domain;
    using MediatR;

    /// <summary>
    /// Resolves the signed-in player of a PokeLoL request.
    /// </summary>
    public static class PokelolPlayers
    {
        /// <summary>
        /// The signed-in player, created on first sight like everywhere else in GameOn!.
        /// </summary>
        /// <param name="mediator">Mediator.</param>
        /// <param name="connected">Signed-in user.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The player.</returns>
        public static async Task<Player> Require(ISender mediator, ConnectedPlayerDto connected, CancellationToken cancellationToken)
            => await mediator.Send(new GetConnectedPlayerQuery { ConnectedPlayer = connected }, cancellationToken)
               ?? throw new PokelolEngineException("Joueur introuvable.", 401);

        /// <summary>
        /// The signed-in player when there is one, for read-only routes anyone may call.
        /// </summary>
        /// <param name="mediator">Mediator.</param>
        /// <param name="connected">Signed-in user, or null.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The player ID, or null.</returns>
        public static async Task<int?> Optional(ISender mediator, ConnectedPlayerDto? connected, CancellationToken cancellationToken)
            => connected is null ? null : (await mediator.Send(new GetConnectedPlayerQuery { ConnectedPlayer = connected }, cancellationToken))?.Id;
    }
}
