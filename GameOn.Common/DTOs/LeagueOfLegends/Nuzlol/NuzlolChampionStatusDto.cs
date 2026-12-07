// <copyright file="NuzlolChampionStatusDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What the rules say about a champion right now.
    /// </summary>
    public class NuzlolChampionStatusDto
    {
        /// <summary>
        /// Gets or sets a value indicating whether the champion is capricious: its next game is played with the build it insists on (<see cref="NuzlolChampion.Whim"/>).
        /// </summary>
        public bool Resting { get; set; }

        /// <summary>
        /// Gets or sets the risks of leaving, and what to do.
        /// </summary>
        public List<NuzlolLeaveRisk> Risks { get; set; } = new List<NuzlolLeaveRisk>();
    }
}
