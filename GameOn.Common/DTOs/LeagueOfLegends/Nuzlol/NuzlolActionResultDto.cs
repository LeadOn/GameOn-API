// <copyright file="NuzlolActionResultDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The run after an action, with the notifications it produced.
    /// </summary>
    public class NuzlolActionResultDto
    {
        /// <summary>
        /// Gets or sets the run.
        /// </summary>
        public NuzlolRunDto Run { get; set; } = new NuzlolRunDto();

        /// <summary>
        /// Gets or sets the notifications.
        /// </summary>
        public List<NuzlolToast> Toasts { get; set; } = new List<NuzlolToast>();
    }
}
