// <copyright file="PokelolDrop.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A champion dropped on a kill.
    /// </summary>
    public class PokelolDrop
    {
        /// <summary>
        /// Gets or sets the new champion's run ID.
        /// </summary>
        public string Uid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the numeric champion key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Data Dragon ID.
        /// </summary>
        public string? Id { get; set; }

        /// <summary>
        /// Gets or sets the champion name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the drop is shiny.
        /// </summary>
        public bool Shiny { get; set; }

        /// <summary>
        /// Gets or sets which kill on that champion dropped it.
        /// </summary>
        public int Kill { get; set; }
    }
}
