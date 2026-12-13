// <copyright file="UpdateRankedSeasonCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Commands.UpdateRankedSeason
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using MediatR;

    /// <summary>
    /// UpdateRankedSeasonCommand class. An admin writes an account's rank over one season by hand: the row is
    /// then the admin's, and no reading of the League client replaces it.
    /// </summary>
    public class UpdateRankedSeasonCommand : IRequest<UpdateRankedSeasonResult>
    {
        /// <summary>
        /// Gets or sets the correction.
        /// </summary>
        public LoLRankedSeasonUpdateDto Update { get; set; } = new LoLRankedSeasonUpdateDto();
    }
}
