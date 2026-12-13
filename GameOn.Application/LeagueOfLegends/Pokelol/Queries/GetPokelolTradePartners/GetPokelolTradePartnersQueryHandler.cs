// <copyright file="GetPokelolTradePartnersQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolTradePartners
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// GetPokelolTradePartnersQueryHandler class.
    /// </summary>
    public class GetPokelolTradePartnersQueryHandler : IRequestHandler<GetPokelolTradePartnersQuery, List<PokelolTradePartnerDto>>
    {
        private readonly IPokelolTradeService trades;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolTradePartnersQueryHandler"/> class.
        /// </summary>
        /// <param name="trades">Trade service.</param>
        /// <param name="mediator">Mediator.</param>
        public GetPokelolTradePartnersQueryHandler(IPokelolTradeService trades, ISender mediator)
        {
            this.trades = trades;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<List<PokelolTradePartnerDto>> Handle(GetPokelolTradePartnersQuery request, CancellationToken cancellationToken)
        {
            var player = await PokelolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            return await this.trades.Partners(request.RunId, player.Id, cancellationToken);
        }
    }
}
