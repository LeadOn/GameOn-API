// <copyright file="PokelolPositionPool.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System.Collections.Generic;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <summary>
    /// The builds of a champion at one position it is really played at: several starts of item paths, the late items
    /// that complete them, and several rune pages, any of which can be drawn together.
    /// </summary>
    public class PokelolPositionPool
    {
        /// <summary>
        /// Gets or sets the position, in French (Top, Jungle, Mid, ADC, Support). It only says where the build was
        /// read: no position is ever imposed, and the archetype comes from the items.
        /// </summary>
        public string Role { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the share of the champion's games played at this position (0-1).
        /// </summary>
        public double Share { get; set; }

        /// <summary>
        /// Gets or sets the starts of the item paths, finished items only: the support item where it is bought, the
        /// core items and a pair of boots. The draw completes them to six from <see cref="Late"/>.
        /// </summary>
        public List<List<int>> ItemSets { get; set; } = new List<List<int>>();

        /// <summary>
        /// Gets or sets the late items that complete a path, weighted by how often they are built.
        /// </summary>
        public List<PokelolWeightedItem> Late { get; set; } = new List<PokelolWeightedItem>();

        /// <summary>
        /// Gets or sets the rune pages, one per keystone.
        /// </summary>
        public List<PokelolRunePage> Pages { get; set; } = new List<PokelolRunePage>();

        /// <summary>
        /// Gets or sets the summoner spell pairs, most played first. Empty in the shipped snapshot: the position's
        /// usual pair is imposed then (<see cref="PokelolBuildPool.DefaultSpells"/>).
        /// </summary>
        public List<List<int>> Spells { get; set; } = new List<List<int>>();
    }
}
