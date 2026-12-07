// <copyright file="PokelolActionResultDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The run after an action, with the notifications it produced.
    /// </summary>
    public class PokelolActionResultDto
    {
        /// <summary>
        /// Gets or sets the run.
        /// </summary>
        public PokelolRunDto Run { get; set; } = new PokelolRunDto();

        /// <summary>
        /// Gets or sets the notifications.
        /// </summary>
        public List<PokelolToast> Toasts { get; set; } = new List<PokelolToast>();
    }
}
