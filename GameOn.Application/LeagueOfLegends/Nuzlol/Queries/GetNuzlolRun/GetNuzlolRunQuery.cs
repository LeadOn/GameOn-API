// <copyright file="GetNuzlolRunQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolRun
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// A run, readable by anyone; its owner gets the right to act on it.
    /// </summary>
    public class GetNuzlolRunQuery : IRequest<NuzlolRunDto>
    {
        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets the signed-in user, when there is one.
        /// </summary>
        public ConnectedPlayerDto? ConnectedPlayer { get; set; }
    }
}
