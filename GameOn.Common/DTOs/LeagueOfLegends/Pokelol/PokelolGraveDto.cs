// <copyright file="PokelolGraveDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// The grave of a champion another player lost, as it stands on the road of a run: there one may leave a flower.
    /// </summary>
    public class PokelolGraveDto
    {
        /// <summary>
        /// Gets or sets the champion's UID in its run.
        /// </summary>
        public string Uid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion ID.
        /// </summary>
        public string ChampionId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets its name: the nickname when it has one.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the level it reached.
        /// </summary>
        public int Level { get; set; }

        /// <summary>
        /// Gets or sets what the grave says.
        /// </summary>
        public string Epitaph { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the rank the run held when it fell: where it stands on the road.
        /// </summary>
        public PokelolRank? Rank { get; set; }

        /// <summary>
        /// Gets or sets the flowers left on it.
        /// </summary>
        public List<PokelolFlower> Flowers { get; set; } = new List<PokelolFlower>();
    }
}
