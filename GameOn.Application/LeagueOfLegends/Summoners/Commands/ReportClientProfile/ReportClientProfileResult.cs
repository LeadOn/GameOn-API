// <copyright file="ReportClientProfileResult.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Commands.ReportClientProfile
{
    using GameOn.Common.DTOs.LeagueOfLegends;

    /// <summary>
    /// Why a client profile report was refused, or that it was not.
    /// </summary>
    public enum ReportClientProfileStatus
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
        /// The account is not one of the signed-in player's.
        /// </summary>
        NotYourAccount,

        /// <summary>
        /// The report is malformed.
        /// </summary>
        Invalid,
    }

    /// <summary>
    /// ReportClientProfileResult class.
    /// </summary>
    public class ReportClientProfileResult
    {
        /// <summary>
        /// Gets or sets the status.
        /// </summary>
        public ReportClientProfileStatus Status { get; set; }

        /// <summary>
        /// Gets or sets a message for a refusal (English, for the caller's logs).
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Gets or sets the outcome, when recorded.
        /// </summary>
        public LoLClientProfileResultDto? Result { get; set; }
    }
}
