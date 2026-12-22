// <copyright file="PokelolNormalizedEnemy.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <summary>
    /// An enemy in a finished game.
    /// </summary>
    public class PokelolNormalizedEnemy
    {
        /// <summary>
        /// Gets or sets the champion (numeric key).
        /// </summary>
        public string ChampionKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets its items at the end of the game.
        /// </summary>
        public List<int> Items { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets its runes, when known.
        /// </summary>
        public PokelolRunePage? Perks { get; set; }

        /// <summary>
        /// Gets or sets its position.
        /// </summary>
        public string? Position { get; set; }

        /// <summary>
        /// Gets or sets how many times the run's player killed it.
        /// </summary>
        public int KillsByMe { get; set; }

        /// <summary>
        /// Gets or sets when the run's player first killed it, in milliseconds of the game; null when it never did.
        /// </summary>
        public int? FirstKillAt { get; set; }

        /// <summary>
        /// Gets or sets how many of its deaths the run's player assisted.
        /// </summary>
        public int AssistsByMe { get; set; }

        /// <summary>
        /// Gets or sets how many times it killed the run's player.
        /// </summary>
        public int KilledMe { get; set; }
    }
}
