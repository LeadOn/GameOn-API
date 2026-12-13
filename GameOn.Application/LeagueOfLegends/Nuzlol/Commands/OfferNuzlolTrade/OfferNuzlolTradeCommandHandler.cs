// <copyright file="OfferNuzlolTradeCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.OfferNuzlolTrade
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// OfferNuzlolTradeCommandHandler class.
    /// </summary>
    public class OfferNuzlolTradeCommandHandler : IRequestHandler<OfferNuzlolTradeCommand, NuzlolActionResultDto>
    {
        private readonly INuzlolTradeService trades;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="OfferNuzlolTradeCommandHandler"/> class.
        /// </summary>
        /// <param name="trades">Trade service.</param>
        /// <param name="mediator">Mediator.</param>
        public OfferNuzlolTradeCommandHandler(INuzlolTradeService trades, ISender mediator)
        {
            this.trades = trades;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<NuzlolActionResultDto> Handle(OfferNuzlolTradeCommand request, CancellationToken cancellationToken)
        {
            var player = await NuzlolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            return await this.trades.Offer(request.RunId, player.Id, request.Request, cancellationToken);
        }
    }
}
