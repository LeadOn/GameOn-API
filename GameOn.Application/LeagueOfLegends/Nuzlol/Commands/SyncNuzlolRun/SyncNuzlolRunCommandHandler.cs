// <copyright file="SyncNuzlolRunCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.SyncNuzlolRun
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// SyncNuzlolRunCommandHandler class.
    /// </summary>
    public class SyncNuzlolRunCommandHandler : IRequestHandler<SyncNuzlolRunCommand, NuzlolActionResultDto>
    {
        private readonly INuzlolRunService runs;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="SyncNuzlolRunCommandHandler"/> class.
        /// </summary>
        /// <param name="runs">Run service.</param>
        /// <param name="mediator">Mediator.</param>
        public SyncNuzlolRunCommandHandler(INuzlolRunService runs, ISender mediator)
        {
            this.runs = runs;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<NuzlolActionResultDto> Handle(SyncNuzlolRunCommand request, CancellationToken cancellationToken)
        {
            // Anyone in the crew may ask a run to look for its games: it only applies what Riot already says.
            var player = await NuzlolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            return await this.runs.Sync(request.RunId, player.Id, request.Refresh, cancellationToken);
        }
    }
}
