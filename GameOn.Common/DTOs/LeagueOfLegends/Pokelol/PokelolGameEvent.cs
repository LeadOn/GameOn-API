// <copyright file="PokelolGameEvent.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// What a game is worth beyond its result: a capture game, an objective that pays shop gold, or double experience.
    /// </summary>
    public class PokelolGameEvent
    {
        /// <summary>
        /// Gets or sets the kind: capture, objective or doubleXp.
        /// </summary>
        public string Kind { get; set; } = "objective";

        /// <summary>
        /// Gets or sets the objective type (kills, deathless, kda, soul, baron, firstBlood, vision, cs, damage, fast, kp), null for the other kinds.
        /// </summary>
        public string? Type { get; set; }

        /// <summary>
        /// Gets or sets the objective threshold.
        /// </summary>
        public double? N { get; set; }

        /// <summary>
        /// Gets or sets the French label.
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the shop gold an objective pays.
        /// </summary>
        public int Gold { get; set; }

        /// <summary>
        /// Gets or sets whether the objective was met, once the game is played; null before.
        /// </summary>
        public bool? Done { get; set; }

        /// <summary>
        /// Gets or sets the item to end the game with, for an `item` objective: it is part of the build in that game.
        /// </summary>
        public int? Item { get; set; }

        /// <summary>
        /// Gets or sets what a met objective pays from rules version 5: `loot`, a chest to open. Null: gold.
        /// </summary>
        public string? Reward { get; set; }
    }
}
