// <copyright file="PokelolCreateRunRequest.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A new run.
    /// </summary>
    public class PokelolCreateRunRequest
    {
        /// <summary>
        /// Gets or sets the mode: solo, flex or normal.
        /// </summary>
        public string Mode { get; set; } = "solo";

        /// <summary>
        /// Gets or sets the rules (defaults when omitted).
        /// </summary>
        public PokelolRules? Rules { get; set; }
    }
}
