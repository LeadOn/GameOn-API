// <copyright file="UpgradePokelolRunCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.UpgradePokelolRun
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// UpgradePokelolRunCommand class. Upgrades an existing run to a newer rules version (admins only).
    /// </summary>
    public class UpgradePokelolRunCommand : IRequest<PokelolAdminRunUpgradeResultDto>
    {
        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets the upgrade request.
        /// </summary>
        public PokelolAdminRunUpgradeRequest Request { get; set; } = new PokelolAdminRunUpgradeRequest();
    }
}
