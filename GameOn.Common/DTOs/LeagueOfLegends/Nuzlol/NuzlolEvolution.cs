// <copyright file="NuzlolEvolution.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System.Collections.Generic;

    /// <summary>
    /// A champion as it was before its evolution: what it falls back to when its second life is spent.
    /// </summary>
    public class NuzlolEvolution
    {
        /// <summary>
        /// Gets or sets the skin number before the evolution.
        /// </summary>
        public int SkinNum { get; set; }

        /// <summary>
        /// Gets or sets the skin name before the evolution.
        /// </summary>
        public string SkinName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the archetype before the evolution.
        /// </summary>
        public string? Build { get; set; }

        /// <summary>
        /// Gets or sets the imposed build before the evolution.
        /// </summary>
        public NuzlolKit Kit { get; set; } = new NuzlolKit();

        /// <summary>
        /// Gets or sets the extra items before the evolution (kept only for the record: a fallen champion is back at level 1).
        /// </summary>
        public List<int> ExtraItems { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the game the champion evolved after.
        /// </summary>
        public int GameNo { get; set; }
    }
}
