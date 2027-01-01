// <copyright file="PokelolPathInfo.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// A path a crossroads may lead to.
    /// </summary>
    public class PokelolPathInfo
    {
        /// <summary>
        /// Gets or sets the path.
        /// </summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets its name, in French.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets what it brings and costs, in French.
        /// </summary>
        public string Text { get; set; } = string.Empty;
    }
}
