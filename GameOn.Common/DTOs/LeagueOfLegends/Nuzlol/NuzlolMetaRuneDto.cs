// <copyright file="NuzlolMetaRuneDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A keystone as the NuzLoL front needs it.
    /// </summary>
    public class NuzlolMetaRuneDto
    {
        /// <summary>
        /// Gets or sets the rune ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the icon path.
        /// </summary>
        public string Icon { get; set; } = string.Empty;
    }
}
