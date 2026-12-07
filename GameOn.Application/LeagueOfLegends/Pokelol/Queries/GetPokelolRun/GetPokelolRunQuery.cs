// <copyright file="GetPokelolRunQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolRun
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// A run, readable by anyone; its owner gets the right to act on it.
    /// </summary>
    public class GetPokelolRunQuery : IRequest<PokelolRunDto>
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
