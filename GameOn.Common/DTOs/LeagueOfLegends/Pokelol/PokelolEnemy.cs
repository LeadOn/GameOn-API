// <copyright file="PokelolEnemy.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// An enemy of a recorded game.
    /// </summary>
    public class PokelolEnemy
    {
        /// <summary>
        /// Gets or sets the numeric champion key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Data Dragon ID.
        /// </summary>
        public string? Id { get; set; }

        /// <summary>
        /// Gets or sets the champion name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many times the run's player killed it.
        /// </summary>
        public int KillsByMe { get; set; }

        /// <summary>
        /// Gets or sets how many of its deaths the run's player assisted.
        /// </summary>
        public int AssistsByMe { get; set; }

        /// <summary>
        /// Gets or sets how many times it killed the run's player.
        /// </summary>
        public int KilledMe { get; set; }

        /// <summary>
        /// Gets or sets its items at the end of the game.
        /// </summary>
        public List<int> Items { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets its runes.
        /// </summary>
        public PokelolRunePage? Perks { get; set; }

        /// <summary>
        /// Gets or sets its summoner spells, empty when unknown.
        /// </summary>
        public List<int> Spells { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets its archetype, read from its items.
        /// </summary>
        public string? Build { get; set; }

        /// <summary>
        /// Gets or sets its position.
        /// </summary>
        public string? Position { get; set; }
    }
}
