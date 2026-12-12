// <copyright file="EditNuzlolRunCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.EditNuzlolRun
{
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// Replaces a run's document, by an admin, for the cases the rules did not foresee.
    /// </summary>
    public class EditNuzlolRunCommand : IRequest<NuzlolAdminRunDocumentDto>
    {
        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets the edit.
        /// </summary>
        public NuzlolAdminRunEditRequest Request { get; set; } = new NuzlolAdminRunEditRequest();
    }
}
