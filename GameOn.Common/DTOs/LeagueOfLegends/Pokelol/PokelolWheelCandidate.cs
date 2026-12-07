// <copyright file="PokelolWheelCandidate.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A champion on a capture wheel.
    /// </summary>
    public class PokelolWheelCandidate
    {
        /// <summary>
        /// Gets or sets the numeric champion key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Data Dragon ID.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion title.
        /// </summary>
        public string Title { get; set; } = string.Empty;
    }
}
