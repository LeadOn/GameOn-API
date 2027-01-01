// <copyright file="FlowerPokelolGraveCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.FlowerPokelolGrave
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// FlowerPokelolGraveCommandHandler class.
    /// </summary>
    public class FlowerPokelolGraveCommandHandler : IRequestHandler<FlowerPokelolGraveCommand, PokelolRunDto>
    {
        private readonly IPokelolRunService runs;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="FlowerPokelolGraveCommandHandler"/> class.
        /// </summary>
        /// <param name="runs">Run service.</param>
        /// <param name="mediator">Mediator.</param>
        public FlowerPokelolGraveCommandHandler(IPokelolRunService runs, ISender mediator)
        {
            this.runs = runs;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<PokelolRunDto> Handle(FlowerPokelolGraveCommand request, CancellationToken cancellationToken)
        {
            var visitor = await PokelolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            return await this.runs.LeaveFlower(request.RunId, request.Uid, visitor, cancellationToken);
        }
    }
}
