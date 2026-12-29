// <copyright file="PokelolEggParent.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// One of the two champions of the run an egg fuses.
    /// </summary>
    public class PokelolEggParent
    {
        /// <summary>
        /// Gets or sets the champion's UID in the run.
        /// </summary>
        public string Uid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the numeric champion key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Data Dragon champion ID.
        /// </summary>
        public string ChampionId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets its main position on OP.GG: TOP, JUNGLE, MID, ADC or SUPPORT.
        /// </summary>
        public string? Role { get; set; }

        /// <summary>
        /// Gets or sets its region slug on Riot's Universe site (null when unaffiliated).
        /// </summary>
        public string? Region { get; set; }

        /// <summary>
        /// Gets or sets its region's French name.
        /// </summary>
        public string? RegionName { get; set; }

        /// <summary>
        /// Gets or sets how it was picked: random or chosen.
        /// </summary>
        public string How { get; set; } = "random";

        /// <summary>
        /// Gets or sets the numeric keys of the champions sharing its position or region when the egg was laid (rules
        /// version 6): what the egg may hatch into once the other parent's game is lost.
        /// </summary>
        public List<string> Pool { get; set; } = new List<string>();
    }
}
