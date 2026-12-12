// <copyright file="GetNuzlolAdminRunQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolAdminRun
{
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// A run and its whole document, for an admin to edit.
    /// </summary>
    public class GetNuzlolAdminRunQuery : IRequest<NuzlolAdminRunDocumentDto>
    {
        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int RunId { get; set; }
    }
}
