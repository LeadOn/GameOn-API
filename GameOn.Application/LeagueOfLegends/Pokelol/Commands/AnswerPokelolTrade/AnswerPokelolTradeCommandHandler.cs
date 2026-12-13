// <copyright file="AnswerPokelolTradeCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.AnswerPokelolTrade
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// AnswerPokelolTradeCommandHandler class.
    /// </summary>
    public class AnswerPokelolTradeCommandHandler : IRequestHandler<AnswerPokelolTradeCommand, PokelolActionResultDto>
    {
        private readonly IPokelolTradeService trades;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="AnswerPokelolTradeCommandHandler"/> class.
        /// </summary>
        /// <param name="trades">Trade service.</param>
        /// <param name="mediator">Mediator.</param>
        public AnswerPokelolTradeCommandHandler(IPokelolTradeService trades, ISender mediator)
        {
            this.trades = trades;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<PokelolActionResultDto> Handle(AnswerPokelolTradeCommand request, CancellationToken cancellationToken)
        {
            var player = await PokelolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            return await this.trades.Answer(request.TradeId, player.Id, request.Answer, cancellationToken);
        }
    }
}
