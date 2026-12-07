// <copyright file="PokelolLeaveRisk.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// Why a team champion may leave, and what to do about it.
    /// </summary>
    public class PokelolLeaveRisk
    {
        /// <summary>
        /// Gets or sets the kind of risk: sad or leave.
        /// </summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the severity: warn or critical.
        /// </summary>
        public string Level { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the short label, in French.
        /// </summary>
        public string Short { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the reason, in French.
        /// </summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the way out, in French.
        /// </summary>
        public string Fix { get; set; } = string.Empty;
    }
}
