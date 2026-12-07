// <copyright file="OpggChampionRole.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Models
{
    /// <summary>
    /// A position a champion is played at, with how often.
    /// </summary>
    public class OpggChampionRole
    {
        /// <summary>
        /// Gets or sets the position: TOP, JUNGLE, MID, ADC or SUPPORT.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many ranked games the champion was played at this position on the current patch.
        /// </summary>
        public long Play { get; set; }

        /// <summary>
        /// Gets or sets the share of the champion's games played at this position (0-1).
        /// </summary>
        public double RoleRate { get; set; }
    }
}
