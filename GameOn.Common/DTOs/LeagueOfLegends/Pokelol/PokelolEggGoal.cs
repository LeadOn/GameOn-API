// <copyright file="PokelolEggGoal.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// One goal an egg needs to hatch.
    /// </summary>
    public class PokelolEggGoal
    {
        /// <summary>
        /// Gets or sets the goal type (wins, streak, kills, deathless, kda, vision, damage, fast, cs, diff, item).
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the threshold.
        /// </summary>
        public double? N { get; set; }

        /// <summary>
        /// Gets or sets the progress.
        /// </summary>
        public int Progress { get; set; }

        /// <summary>
        /// Gets or sets the progress needed.
        /// </summary>
        public int Target { get; set; } = 1;

        /// <summary>
        /// Gets or sets a value indicating whether the goal is met.
        /// </summary>
        public bool Done { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the goal was missed for good (rules version 6): the game with that parent
        /// was lost, or the parent fell before it.
        /// </summary>
        public bool Lost { get; set; }

        /// <summary>
        /// Gets or sets the champions already won with (diff goals).
        /// </summary>
        public List<string> Seen { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the item to finish (item goals).
        /// </summary>
        public int? Item { get; set; }

        /// <summary>
        /// Gets or sets the item name (item goals).
        /// </summary>
        public string? ItemName { get; set; }

        /// <summary>
        /// Gets or sets the goal, in French.
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parent the goal is about, by champion UID (parent goals).
        /// </summary>
        public string? ParentUid { get; set; }

        /// <summary>
        /// Gets or sets the numeric keys of the champions that count for the goal (parent and region goals).
        /// </summary>
        public List<string> Keys { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the position the goal asks for, as Riot spells it: TOP, JUNGLE, MIDDLE, BOTTOM or UTILITY (role goals).
        /// </summary>
        public string? Position { get; set; }

        /// <summary>
        /// Gets or sets what the goal names, in French: a parent, both parents, a region or a position.
        /// </summary>
        public string? Subject { get; set; }
    }
}
