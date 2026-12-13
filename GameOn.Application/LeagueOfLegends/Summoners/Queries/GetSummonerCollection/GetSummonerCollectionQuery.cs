// <copyright file="GetSummonerCollectionQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Queries.GetSummonerCollection
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using MediatR;

    /// <summary>
    /// GetSummonerCollectionQuery class. The champions and skins an account owns, as the desktop app last
    /// read them (stored by PokeLoL's skins route, on the account's <c>PokelolProfile</c>).
    /// </summary>
    public class GetSummonerCollectionQuery : IRequest<LoLCollectionDto?>
    {
        /// <summary>
        /// Gets or sets the account (player) ID.
        /// </summary>
        public int PlayerId { get; set; }
    }
}
