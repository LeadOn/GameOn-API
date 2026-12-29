// <copyright file="PokelolAdminRunUpgradeRequest.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// An admin's request to upgrade an existing run to a newer rules version.
    /// </summary>
    public class PokelolAdminRunUpgradeRequest
    {
        /// <summary>
        /// Gets or sets the rules version to migrate the run to; null uses the current rules version.
        /// </summary>
        public int? TargetVersion { get; set; }

        /// <summary>
        /// Gets or sets an optional <see cref="PokelolAdminRunDocumentDto.Revision"/> fingerprint: when provided,
        /// the upgrade is refused (409) if the stored document changed since it was read.
        /// </summary>
        public string? Revision { get; set; }

        /// <summary>
        /// Gets or sets why the run is upgraded, written in its journal (optional, 200 characters at most).
        /// </summary>
        public string? Reason { get; set; }
    }
}
