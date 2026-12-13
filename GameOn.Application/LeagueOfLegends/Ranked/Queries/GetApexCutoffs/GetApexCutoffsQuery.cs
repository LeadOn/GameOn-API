// <copyright file="GetApexCutoffsQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Queries.GetApexCutoffs
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using MediatR;

    /// <summary>
    /// GetApexCutoffsQuery class. What Grandmaster and Challenger took in a queue, as last read.
    /// </summary>
    public class GetApexCutoffsQuery : IRequest<LoLApexDto?>
    {
        /// <summary>
        /// Gets or sets the queue (RANKED_SOLO_5x5 or RANKED_FLEX_SR).
        /// </summary>
        public string QueueType { get; set; } = string.Empty;
    }
}
