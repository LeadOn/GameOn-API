// <copyright file="PokelolFlower.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;

    /// <summary>
    /// A flower another player left on a grave.
    /// </summary>
    public class PokelolFlower
    {
        /// <summary>
        /// Gets or sets who left it.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets their nickname.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when.
        /// </summary>
        public DateTime On { get; set; }
    }
}
