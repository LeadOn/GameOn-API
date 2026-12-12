// <copyright file="EditPokelolRunCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.EditPokelolRun
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// Replaces a run's document, by an admin, for the cases the rules did not foresee.
    /// </summary>
    public class EditPokelolRunCommand : IRequest<PokelolAdminRunDocumentDto>
    {
        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets the edit.
        /// </summary>
        public PokelolAdminRunEditRequest Request { get; set; } = new PokelolAdminRunEditRequest();
    }
}
