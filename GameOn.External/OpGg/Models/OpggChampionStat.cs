// <copyright file="OpggChampionStat.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Models
{
    /// <summary>
    /// One champion's season aggregate from OP.GG (<c>most_champions</c>).
    /// </summary>
    public class OpggChampionStat
    {
        /// <summary>
        /// Gets or sets Riot's numeric champion ID.
        /// </summary>
        public int ChampionId { get; set; }

        /// <summary>
        /// Gets or sets the champion name.
        /// </summary>
        public string ChampionName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets games played on this champion in the season.
        /// </summary>
        public int Games { get; set; }

        /// <summary>
        /// Gets or sets wins on this champion in the season.
        /// </summary>
        public int Wins { get; set; }

        /// <summary>
        /// Gets or sets losses on this champion in the season.
        /// </summary>
        public int Losses { get; set; }
    }
}
