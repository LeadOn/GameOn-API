// <copyright file="PokelolMetaSpellDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A summoner spell a run may allow.
    /// </summary>
    public class PokelolMetaSpellDto
    {
        /// <summary>
        /// Gets or sets the Riot ID (4 for Flash).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the French name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Data Dragon ID ("SummonerFlash"), which names its icon.
        /// </summary>
        public string Key { get; set; } = string.Empty;
    }
}
