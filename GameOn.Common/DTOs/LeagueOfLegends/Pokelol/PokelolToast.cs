// <copyright file="PokelolToast.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A notification produced by an action or a game, shown once.
    /// </summary>
    public class PokelolToast
    {
        /// <summary>
        /// Gets or sets the kind: info, warn, death, capture, drop, level, round, badge.
        /// </summary>
        public string Kind { get; set; } = "info";

        /// <summary>
        /// Gets or sets the title, in French.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the text, in French.
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Data Dragon ID of the champion it is about.
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Gets or sets the UID of the champion that just joined the run (drop, egg), so its arrival window can name it.
        /// </summary>
        public string? Uid { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the champion it is about arrived shiny (a capture, a drop, a hatched
        /// egg). The title still opens with « ✦ SHINY ! » for the fronts that read it there.
        /// </summary>
        public bool Shiny { get; set; }
    }
}
