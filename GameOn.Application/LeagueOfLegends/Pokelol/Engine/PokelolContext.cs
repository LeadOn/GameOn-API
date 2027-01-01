// <copyright file="PokelolContext.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;

    /// <summary>
    /// What the rule engine needs besides the run: the patch data, the player's skins, randomness and the clock.
    /// </summary>
    public class PokelolContext
    {
        /// <summary>
        /// Gets or sets the patch data.
        /// </summary>
        public DataDragonCatalog Catalog { get; set; } = new DataDragonCatalog();

        /// <summary>
        /// Gets or sets the skins the player owns (champion key to skin numbers), null until the League client was read.
        /// </summary>
        public Dictionary<string, List<int>>? OwnedSkins { get; set; }

        /// <summary>
        /// Gets or sets the keys of the champions the player owns, null until the League client told them.
        /// </summary>
        public HashSet<string>? OwnedChampions { get; set; }

        /// <summary>
        /// Gets or sets what the skins are worth.
        /// </summary>
        public PokelolSkinValues SkinValues { get; set; } = new PokelolSkinValues();

        /// <summary>
        /// Gets or sets the random source of the non-deterministic draws (starters, wheels, eggs).
        /// </summary>
        public Random Rng { get; set; } = new Random();

        /// <summary>
        /// Gets or sets the current time.
        /// </summary>
        public DateTime Now { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the champions' positions and regions, null when they could not be read.
        /// </summary>
        public PokelolTraits? Traits { get; set; }
    }
}
