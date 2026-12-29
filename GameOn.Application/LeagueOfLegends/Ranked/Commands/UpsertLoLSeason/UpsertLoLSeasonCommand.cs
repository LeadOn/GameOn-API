// <copyright file="UpsertLoLSeasonCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Commands.UpsertLoLSeason
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using MediatR;

    /// <summary>
    /// UpsertLoLSeasonCommand class. Creates or updates a split in the <c>LoLSeason</c> catalogue (admin) and
    /// re-links affected rank history snapshots.
    /// </summary>
    public class UpsertLoLSeasonCommand : IRequest<UpsertLoLSeasonResult>
    {
        /// <summary>
        /// Gets or sets Riot's season ID.
        /// </summary>
        public int SeasonId { get; set; }

        /// <summary>
        /// Gets or sets the season payload.
        /// </summary>
        public LoLSeasonUpsertDto Season { get; set; } = null!;
    }
}
