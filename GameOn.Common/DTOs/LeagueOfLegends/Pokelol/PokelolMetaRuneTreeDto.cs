// <copyright file="PokelolMetaRuneTreeDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A rune tree as the PokeLoL front needs it.
    /// </summary>
    public class PokelolMetaRuneTreeDto
    {
        /// <summary>
        /// Gets or sets the tree ID.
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

        /// <summary>
        /// Gets or sets the keystones.
        /// </summary>
        public List<PokelolMetaRuneDto> Keystones { get; set; } = new List<PokelolMetaRuneDto>();

        /// <summary>
        /// Gets or sets the tree's other runes, slot by slot: the rest of a rune page.
        /// </summary>
        public List<PokelolMetaRuneDto> Runes { get; set; } = new List<PokelolMetaRuneDto>();

        /// <summary>
        /// Gets or sets the ids of <see cref="Runes"/>, row by row: a page takes one rune per row of its primary tree,
        /// and two runes from two rows of its secondary tree.
        /// </summary>
        public List<List<int>> Rows { get; set; } = new List<List<int>>();
    }
}
