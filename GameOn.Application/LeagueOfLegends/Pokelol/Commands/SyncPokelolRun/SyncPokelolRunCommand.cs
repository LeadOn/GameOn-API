// <copyright file="SyncPokelolRunCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.SyncPokelolRun
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// Looks for the games a run has not seen yet, asking Riot first when told to (a game just ended).
    /// </summary>
    public class SyncPokelolRunCommand : IRequest<PokelolActionResultDto>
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
