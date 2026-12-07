// <copyright file="GetNuzlolRunQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolRun
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// GetNuzlolRunQueryHandler class.
    /// </summary>
    public class GetNuzlolRunQueryHandler : IRequestHandler<GetNuzlolRunQuery, NuzlolRunDto>
    {
        private readonly INuzlolRunService runs;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetNuzlolRunQueryHandler"/> class.
        /// </summary>
        /// <param name="runs">Run service.</param>
        /// <param name="mediator">Mediator.</param>
        public GetNuzlolRunQueryHandler(INuzlolRunService runs, ISender mediator)
        {
            this.runs = runs;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<NuzlolRunDto> Handle(GetNuzlolRunQuery request, CancellationToken cancellationToken)
        {
            var viewer = await NuzlolPlayers.Optional(this.mediator, request.ConnectedPlayer, cancellationToken);
            return await this.runs.View(request.RunId, viewer, cancellationToken);
        }
    }
}
