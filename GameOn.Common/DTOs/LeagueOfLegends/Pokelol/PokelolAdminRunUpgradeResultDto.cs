// <copyright file="PokelolAdminRunUpgradeResultDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// The result of an admin upgrading a run to a newer rules version: the updated admin document plus a summary
    /// of what was adapted to fit the target rules.
    /// </summary>
    public class PokelolAdminRunUpgradeResultDto : PokelolAdminRunDocumentDto
    {
        /// <summary>
        /// Gets or sets the rules version the run was on before the upgrade.
        /// </summary>
        public int FromVersion { get; set; }

        /// <summary>
        /// Gets or sets the rules version the run is now on.
        /// </summary>
        public int ToVersion { get; set; }

        /// <summary>
        /// Gets or sets the run's gold before the upgrade.
        /// </summary>
        public int GoldBefore { get; set; }

        /// <summary>
        /// Gets or sets the run's gold after the upgrade.
        /// </summary>
        public int GoldAfter { get; set; }

        /// <summary>
        /// Gets or sets the human-readable summary of each adjustment applied during the migration (in French).
        /// </summary>
        public List<string> Changes { get; set; } = new List<string>();
    }
}
