// <copyright file="ReportClientProfileCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Commands.ReportClientProfile
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using MediatR;

    /// <summary>
    /// ReportClientProfileCommand class. Records what a player's League client says of an account that Riot's
    /// public API does not serve: its honor, and the peaks and ends of the splits.
    /// </summary>
    public class ReportClientProfileCommand : IRequest<ReportClientProfileResult>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets the report.
        /// </summary>
        public LoLClientProfileReportDto Report { get; set; } = new LoLClientProfileReportDto();
    }
}
