// <copyright file="GetPokelolRunQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolRun
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// GetPokelolRunQueryHandler class.
    /// </summary>
    public class GetPokelolRunQueryHandler : IRequestHandler<GetPokelolRunQuery, PokelolRunDto>
    {
        private readonly IPokelolRunService runs;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolRunQueryHandler"/> class.
        /// </summary>
        /// <param name="runs">Run service.</param>
        /// <param name="mediator">Mediator.</param>
        public GetPokelolRunQueryHandler(IPokelolRunService runs, ISender mediator)
        {
            this.runs = runs;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<PokelolRunDto> Handle(GetPokelolRunQuery request, CancellationToken cancellationToken)
        {
            var viewer = await PokelolPlayers.Optional(this.mediator, request.ConnectedPlayer, cancellationToken);
            return await this.runs.View(request.RunId, viewer, cancellationToken);
        }
    }
}
