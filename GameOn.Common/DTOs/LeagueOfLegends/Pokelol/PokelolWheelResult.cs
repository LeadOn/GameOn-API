// <copyright file="PokelolWheelResult.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What a capture wheel landed on.
    /// </summary>
    public class PokelolWheelResult
    {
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
        /// Gets or sets a value indicating whether the capture is shiny.
        /// </summary>
        public bool Shiny { get; set; }

        /// <summary>
        /// Gets or sets the base build read on OP.GG, once known.
        /// </summary>
        public PokelolKit? Kit { get; set; }
    }
}
