// <copyright file="OfferNuzlolTradeCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.OfferNuzlolTrade
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// Offers a trade from a run the signed-in player owns to another player's run.
    /// </summary>
    public class OfferNuzlolTradeCommand : IRequest<NuzlolActionResultDto>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets the run offering.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets the offer.
        /// </summary>
        public NuzlolTradeOfferRequest Request { get; set; } = new NuzlolTradeOfferRequest();
    }
}
