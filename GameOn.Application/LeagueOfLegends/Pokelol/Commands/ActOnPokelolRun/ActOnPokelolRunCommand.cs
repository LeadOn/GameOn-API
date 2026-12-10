// <copyright file="ActOnPokelolRunCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.ActOnPokelolRun
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// A player's action on their run: pick a starter, spin the wheel, edit the team, shop, pause...
    /// </summary>
    public class ActOnPokelolRunCommand : IRequest<PokelolActionResultDto>
    {
        /// <summary>
        /// Gets or sets the signed-in user, who must own the run.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets a value indicating whether the player holds the gameon_admin role: only admins set a run's rules.
        /// </summary>
        public bool IsAdmin { get; set; }

        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets the action: starter, pause, resume, abandon, rules, undo, wheel-spin, wheel-confirm, rename,
        /// move, swap, extra-item, keystone, extra-keystone, build-perk, buy or use. A wheel is no longer released
        /// (2026-12-10): the wheels released before keep their "released" status.
        /// </summary>
        public string Action { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the action's parameters.
        /// </summary>
        public PokelolActionRequest Request { get; set; } = new PokelolActionRequest();
    }
}
