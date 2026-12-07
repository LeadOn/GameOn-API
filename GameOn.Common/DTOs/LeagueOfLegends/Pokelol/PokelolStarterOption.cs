// <copyright file="PokelolStarterOption.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A starter offered at the start of a run.
    /// </summary>
    public class PokelolStarterOption
    {
        /// <summary>
        /// Gets or sets the Data Dragon ID.
        /// </summary>
        public string ChampionId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the numeric champion key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the skin drawn.
        /// </summary>
        public int SkinNum { get; set; }

        /// <summary>
        /// Gets or sets the skin name.
        /// </summary>
        public string SkinName { get; set; } = "Skin de base";

        /// <summary>
        /// Gets or sets a value indicating whether the skin is still to draw.
        /// </summary>
        public bool SkinPending { get; set; }

        /// <summary>
        /// Gets or sets the imposed archetype.
        /// </summary>
        public string? Build { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the starter is shiny.
        /// </summary>
        public bool Shiny { get; set; }

        /// <summary>
        /// Gets or sets the base build read on OP.GG, once known.
        /// </summary>
        public PokelolKit? Kit { get; set; }
    }
}
