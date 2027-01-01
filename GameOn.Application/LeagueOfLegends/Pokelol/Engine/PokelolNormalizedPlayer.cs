// <copyright file="PokelolNormalizedPlayer.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <summary>
    /// The run's player in a finished game.
    /// </summary>
    public class PokelolNormalizedPlayer
    {
        /// <summary>
        /// Gets or sets the champion played (numeric key).
        /// </summary>
        public string ChampionKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the game was won.
        /// </summary>
        public bool Win { get; set; }

        /// <summary>
        /// Gets or sets the kills.
        /// </summary>
        public int Kills { get; set; }

        /// <summary>
        /// Gets or sets the deaths.
        /// </summary>
        public int Deaths { get; set; }

        /// <summary>
        /// Gets or sets the assists.
        /// </summary>
        public int Assists { get; set; }

        /// <summary>
        /// Gets or sets the creep score.
        /// </summary>
        public int Cs { get; set; }

        /// <summary>
        /// Gets or sets the damage dealt to champions.
        /// </summary>
        public long Damage { get; set; }

        /// <summary>
        /// Gets or sets the vision score.
        /// </summary>
        public int Vision { get; set; }

        /// <summary>
        /// Gets or sets the items at the end of the game.
        /// </summary>
        public List<int> Items { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the runes, when known.
        /// </summary>
        public PokelolRunePage? Perks { get; set; }

        /// <summary>
        /// Gets or sets the position played.
        /// </summary>
        public string? Position { get; set; }

        /// <summary>
        /// Gets or sets the kill participation, in percent.
        /// </summary>
        public double KillParticipation { get; set; }

        /// <summary>
        /// Gets or sets how many dragons, heralds, barons and turrets the player took part in, null when Riot did not tell.
        /// </summary>
        public int? Objectives { get; set; }
    }
}
