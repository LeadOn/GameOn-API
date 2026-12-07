// <copyright file="RiotUniverseFactions.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotUniverse.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// The region (faction) of every champion, as Riot's Universe site files them.
    /// </summary>
    public class RiotUniverseFactions
    {
        /// <summary>
        /// Gets or sets the faction slug by champion slug (the Data Dragon champion ID in lower case).
        /// </summary>
        public Dictionary<string, string> ChampionFactions { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Gets or sets the localised faction names by faction slug.
        /// </summary>
        public Dictionary<string, string> FactionNames { get; set; } = new Dictionary<string, string>();
    }
}
