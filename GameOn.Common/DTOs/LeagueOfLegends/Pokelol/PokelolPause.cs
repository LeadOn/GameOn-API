// <copyright file="PokelolPause.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A pause of the run.
    /// </summary>
    public class PokelolPause
    {
        /// <summary>
        /// Gets or sets when the pause started.
        /// </summary>
        public DateTime From { get; set; }

        /// <summary>
        /// Gets or sets when it ended.
        /// </summary>
        public DateTime? To { get; set; }
    }
}
