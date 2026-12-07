// <copyright file="GetNuzlolPlayerRunsQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolPlayerRuns
{
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// A player's runs, latest first: the run being played and the memorial of the others.
    /// </summary>
    public class GetNuzlolPlayerRunsQuery : IRequest<List<NuzlolRunCardDto>>
    {
        /// <summary>
        /// Gets or sets the player ID.
        /// </summary>
        public int PlayerId { get; set; }
    }
}
