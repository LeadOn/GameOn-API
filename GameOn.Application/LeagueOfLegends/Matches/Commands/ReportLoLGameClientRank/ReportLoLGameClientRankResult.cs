// <copyright file="ReportLoLGameClientRankResult.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Commands.ReportLoLGameClientRank
{
    using GameOn.Common.DTOs.LeagueOfLegends;

    /// <summary>
    /// Why a client rank report was refused, or that it was not.
    /// </summary>
    public enum ReportLoLGameClientRankStatus
    {
        /// <summary>
        /// Recorded.
        /// </summary>
        Recorded,

        /// <summary>
        /// The signed-in user has no GameOn! player.
        /// </summary>
        PlayerNotFound,

        /// <summary>
        /// The PUUID is not one of the signed-in player's accounts.
        /// </summary>
        NotYourAccount,

        /// <summary>
        /// The match ID, the queue or the readings are malformed.
        /// </summary>
        Invalid,
    }

    /// <summary>
    /// ReportLoLGameClientRankResult class.
    /// </summary>
    public class ReportLoLGameClientRankResult
    {
        /// <summary>
        /// Gets or sets the status.
        /// </summary>
        public ReportLoLGameClientRankStatus Status { get; set; }

        /// <summary>
        /// Gets or sets a message for a refusal (English, for the caller's logs).
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Gets or sets the outcome, when recorded.
        /// </summary>
        public LoLClientRankReportResultDto? Result { get; set; }
    }
}
