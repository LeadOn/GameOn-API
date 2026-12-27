// <copyright file="RecomputeLoLGameStatsCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Commands.RecomputeLoLGameStats
{
    using System;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using MediatR;

    /// <summary>
    /// Recomputes derived participant stats, pillar sub-scores, ratings, and MVP/ACE for stored
    /// League of Legends matches from the database alone, without calling the Riot API.
    /// </summary>
    public class RecomputeLoLGameStatsCommand : IRequest<RecomputeLoLGameStatsResultDto>
    {
        /// <summary>
        /// Gets or sets the oldest match start date to recompute (UTC). Null for every match.
        /// </summary>
        public DateTime? Since { get; set; }

        /// <summary>
        /// Gets or sets an optional player ID to restrict recomputation to matches they played.
        /// </summary>
        public int? PlayerId { get; set; }

        /// <summary>
        /// Gets or sets an optional match ID to recompute a single match.
        /// </summary>
        public string? MatchId { get; set; }
    }
}
