// <copyright file="PokelolAilment.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// What a champion caught by dying to one that poisons, burns or freezes (from rules version 6). One at a time.
    /// </summary>
    public class PokelolAilment
    {
        /// <summary>
        /// Gets or sets its kind: poison or burn (health lost with the time played), freeze (it cannot be played).
        /// </summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many games it still lasts: played with the champion for a poison or a burn, that count for a freeze.
        /// </summary>
        public int Left { get; set; }

        /// <summary>
        /// Gets or sets the champion it was caught from.
        /// </summary>
        public string From { get; set; } = string.Empty;
    }
}
