// <copyright file="NuzlolCreateRunRequest.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A new run.
    /// </summary>
    public class NuzlolCreateRunRequest
    {
        /// <summary>
        /// Gets or sets the mode: solo, flex or normal.
        /// </summary>
        public string Mode { get; set; } = "solo";

        /// <summary>
        /// Gets or sets the rules (defaults when omitted).
        /// </summary>
        public NuzlolRules? Rules { get; set; }
    }
}
