// <copyright file="SyncNuzlolRunCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.SyncNuzlolRun
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// Looks for the games a run has not seen yet, asking Riot first when told to (a game just ended).
    /// </summary>
    public class SyncNuzlolRunCommand : IRequest<NuzlolActionResultDto>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether Riot is asked for new games first.
        /// </summary>
        public bool Refresh { get; set; }
    }
}
