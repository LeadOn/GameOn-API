// <copyright file="PokelolOutcome.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <summary>
    /// What an engine action produced.
    /// </summary>
    public class PokelolOutcome
    {
        /// <summary>
        /// Gets or sets the notifications to show.
        /// </summary>
        public List<PokelolToast> Toasts { get; set; } = new List<PokelolToast>();

        /// <summary>
        /// Gets or sets why a game was skipped, when it was.
        /// </summary>
        public string? Skipped { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the skipped game was a remake.
        /// </summary>
        public bool Remake { get; set; }

        /// <summary>
        /// Gets or sets the game recorded, when one was.
        /// </summary>
        public PokelolGameRecord? Game { get; set; }
    }
}
