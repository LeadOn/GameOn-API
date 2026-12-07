// <copyright file="GetPokelolPlayerRunsQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolPlayerRuns
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// A player's runs, latest first: the run being played and the memorial of the others.
    /// </summary>
    public class GetPokelolPlayerRunsQuery : IRequest<List<PokelolRunCardDto>>
    {
        /// <summary>
        /// Gets or sets the player ID.
        /// </summary>
        public int PlayerId { get; set; }
    }
}
