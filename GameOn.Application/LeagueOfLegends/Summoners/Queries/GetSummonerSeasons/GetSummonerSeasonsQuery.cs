// <copyright file="GetSummonerSeasonsQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Queries.GetSummonerSeasons
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using MediatR;

    /// <summary>
    /// GetSummonerSeasonsQuery class. An account's ranks season by season: peak, end and lowest of each ranked
    /// season and split.
    /// </summary>
    public class GetSummonerSeasonsQuery : IRequest<LoLRankedSeasonsDto?>
    {
        /// <summary>
        /// Gets or sets the account (player) ID.
        /// </summary>
        public int PlayerId { get; set; }
    }
}
