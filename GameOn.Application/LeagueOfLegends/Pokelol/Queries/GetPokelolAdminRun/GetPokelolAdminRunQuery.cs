// <copyright file="GetPokelolAdminRunQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolAdminRun
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// A run and its whole document, for an admin to edit.
    /// </summary>
    public class GetPokelolAdminRunQuery : IRequest<PokelolAdminRunDocumentDto>
    {
        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int RunId { get; set; }
    }
}
