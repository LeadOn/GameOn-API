// <copyright file="AnswerNuzlolTradeCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.AnswerNuzlolTrade
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// Answers a trade offer: the run asked accepts or refuses it, the run offering cancels it.
    /// </summary>
    public class AnswerNuzlolTradeCommand : IRequest<NuzlolActionResultDto>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets the offer ID.
        /// </summary>
        public int TradeId { get; set; }

        /// <summary>
        /// Gets or sets the answer: accept, refuse or cancel.
        /// </summary>
        public string Answer { get; set; } = string.Empty;
    }
}
