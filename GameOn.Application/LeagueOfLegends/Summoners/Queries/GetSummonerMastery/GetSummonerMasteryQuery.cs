// <copyright file="GetSummonerMasteryQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Queries.GetSummonerMastery
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using MediatR;

    /// <summary>
    /// GetSummonerMasteryQuery class. An account's champion mastery, as the job last read it.
    /// </summary>
    public class GetSummonerMasteryQuery : IRequest<LoLMasteryDto?>
    {
        /// <summary>
        /// Gets or sets the account (player) ID.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets how many champions to list, the most points first.
        /// </summary>
        public int Limit { get; set; } = 10;
    }
}
