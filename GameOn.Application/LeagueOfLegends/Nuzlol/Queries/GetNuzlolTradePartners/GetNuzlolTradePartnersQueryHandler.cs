// <copyright file="GetNuzlolTradePartnersQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolTradePartners
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// GetNuzlolTradePartnersQueryHandler class.
    /// </summary>
    public class GetNuzlolTradePartnersQueryHandler : IRequestHandler<GetNuzlolTradePartnersQuery, List<NuzlolTradePartnerDto>>
    {
        private readonly INuzlolTradeService trades;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetNuzlolTradePartnersQueryHandler"/> class.
        /// </summary>
        /// <param name="trades">Trade service.</param>
        /// <param name="mediator">Mediator.</param>
        public GetNuzlolTradePartnersQueryHandler(INuzlolTradeService trades, ISender mediator)
        {
            this.trades = trades;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<List<NuzlolTradePartnerDto>> Handle(GetNuzlolTradePartnersQuery request, CancellationToken cancellationToken)
        {
            var player = await NuzlolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            return await this.trades.Partners(request.RunId, player.Id, cancellationToken);
        }
    }
}
