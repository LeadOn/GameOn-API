// <copyright file="PokelolLiveEnemyDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// An enemy in a game in progress, as the local bridge reads it.
    /// </summary>
    public class PokelolLiveEnemyDto
    {
        /// <summary>
        /// Gets or sets the Data Dragon ID.
        /// </summary>
        public string ChampionId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many times the player killed it so far.
        /// </summary>
        public int KillsByMe { get; set; }

        /// <summary>
        /// Gets or sets how many of its deaths the player assisted so far (desktop app 1.3.0; 0 from an older app).
        /// They roll for a drop in a game played support.
        /// </summary>
        public int AssistsByMe { get; set; }

        /// <summary>
        /// Gets or sets the skin the enemy wears, as the live client reports it.
        /// </summary>
        public int? SkinNum { get; set; }
    }
}
