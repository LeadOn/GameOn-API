// <copyright file="CreateNuzlolRunCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.CreateNuzlolRun
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// Starts a new run for the signed-in player. The run being played, if any, is archived.
    /// </summary>
    public class CreateNuzlolRunCommand : IRequest<NuzlolRunDto>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets a value indicating whether the player holds the gameon_admin role: only admins set a run's rules.
        /// </summary>
        public bool IsAdmin { get; set; }

        /// <summary>
        /// Gets or sets the run asked for.
        /// </summary>
        public NuzlolCreateRunRequest Request { get; set; } = new NuzlolCreateRunRequest();
    }
}
