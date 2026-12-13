// <copyright file="AnswerNuzlolTradeCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.AnswerNuzlolTrade
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// AnswerNuzlolTradeCommandHandler class.
    /// </summary>
    public class AnswerNuzlolTradeCommandHandler : IRequestHandler<AnswerNuzlolTradeCommand, NuzlolActionResultDto>
    {
        private readonly INuzlolTradeService trades;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="AnswerNuzlolTradeCommandHandler"/> class.
        /// </summary>
        /// <param name="trades">Trade service.</param>
        /// <param name="mediator">Mediator.</param>
        public AnswerNuzlolTradeCommandHandler(INuzlolTradeService trades, ISender mediator)
        {
            this.trades = trades;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<NuzlolActionResultDto> Handle(AnswerNuzlolTradeCommand request, CancellationToken cancellationToken)
        {
            var player = await NuzlolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            return await this.trades.Answer(request.TradeId, player.Id, request.Answer, cancellationToken);
        }
    }
}
