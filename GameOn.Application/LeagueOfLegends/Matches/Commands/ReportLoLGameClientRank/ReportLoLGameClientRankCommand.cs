// <copyright file="ReportLoLGameClientRankCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Commands.ReportLoLGameClientRank
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using MediatR;

    /// <summary>
    /// ReportLoLGameClientRankCommand class. Records the rank reading a player's League client took around
    /// one ranked game, then pins the game's LP change from it when the game is already stored.
    /// </summary>
    public class ReportLoLGameClientRankCommand : IRequest<ReportLoLGameClientRankResult>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets the match-v5 match ID (e.g. "EUW1_7212345678").
        /// </summary>
        public string MatchId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the reading.
        /// </summary>
        public LoLClientRankReportRequestDto Report { get; set; } = new LoLClientRankReportRequestDto();
    }
}
