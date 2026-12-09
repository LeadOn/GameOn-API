// <copyright file="OpggPositionBuilds.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// What a champion builds at one position on the current patch, as OP.GG publishes it: several item paths and
    /// several rune pages, each with how often it is picked. Raw item IDs: components may appear, the caller keeps
    /// the finished ones.
    /// </summary>
    public class OpggPositionBuilds
    {
        /// <summary>
        /// Gets or sets the position: TOP, JUNGLE, MID, ADC or SUPPORT.
        /// </summary>
        public string Position { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many ranked games the champion was played at this position on the current patch.
        /// </summary>
        public long Games { get; set; }

        /// <summary>
        /// Gets or sets the core item paths (usually three items), most picked first.
        /// </summary>
        public List<OpggItemPick> Cores { get; set; } = new List<OpggItemPick>();

        /// <summary>
        /// Gets or sets the boots, most picked first.
        /// </summary>
        public List<OpggItemPick> Boots { get; set; } = new List<OpggItemPick>();

        /// <summary>
        /// Gets or sets the items bought later, most picked first.
        /// </summary>
        public List<OpggItemPick> LastItems { get; set; } = new List<OpggItemPick>();

        /// <summary>
        /// Gets or sets the rune pages, one per keystone family, most picked first.
        /// </summary>
        public List<OpggRunePage> RunePages { get; set; } = new List<OpggRunePage>();

        /// <summary>
        /// Gets or sets the summoner spell pairs, most played first.
        /// </summary>
        public List<OpggItemPick> Spells { get; set; } = new List<OpggItemPick>();
    }
}
