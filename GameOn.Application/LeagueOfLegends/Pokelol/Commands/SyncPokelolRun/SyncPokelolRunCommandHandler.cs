// <copyright file="SyncPokelolRunCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.SyncPokelolRun
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// SyncPokelolRunCommandHandler class.
    /// </summary>
    public class SyncPokelolRunCommandHandler : IRequestHandler<SyncPokelolRunCommand, PokelolActionResultDto>
    {
        private readonly IPokelolRunService runs;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="SyncPokelolRunCommandHandler"/> class.
        /// </summary>
        /// <param name="runs">Run service.</param>
        /// <param name="mediator">Mediator.</param>
        public SyncPokelolRunCommandHandler(IPokelolRunService runs, ISender mediator)
        {
            this.runs = runs;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<PokelolActionResultDto> Handle(SyncPokelolRunCommand request, CancellationToken cancellationToken)
        {
            // Anyone in the crew may ask a run to look for its games: it only applies what Riot already says.
            var player = await PokelolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            return await this.runs.Sync(request.RunId, player.Id, request.Refresh, cancellationToken);
        }
    }
}
