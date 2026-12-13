// <copyright file="GetPokelolTradePartnersQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolTradePartners
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// The other players' runs a run of the signed-in player may trade with.
    /// </summary>
    public class GetPokelolTradePartnersQuery : IRequest<List<PokelolTradePartnerDto>>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int RunId { get; set; }
    }
}
