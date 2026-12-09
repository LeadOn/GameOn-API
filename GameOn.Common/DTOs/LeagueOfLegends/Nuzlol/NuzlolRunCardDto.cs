// <copyright file="NuzlolRunCardDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A run in a list: enough to show it without its whole document.
    /// </summary>
    public class NuzlolRunCardDto
    {
        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the player.
        /// </summary>
        public NuzlolPlayerRefDto Player { get; set; } = new NuzlolPlayerRefDto();

        /// <summary>
        /// Gets or sets the run number.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the mode.
        /// </summary>
        public string Mode { get; set; } = "solo";

        /// <summary>
        /// Gets or sets the status.
        /// </summary>
        public string Status { get; set; } = "starter";

        /// <summary>
        /// Gets or sets when the run was created.
        /// </summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>
        /// Gets or sets when it started.
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets when it ended.
        /// </summary>
        public DateTime? EndedOn { get; set; }

        /// <summary>
        /// Gets or sets the current rank.
        /// </summary>
        public NuzlolRank? Rank { get; set; }

        /// <summary>
        /// Gets or sets the report.
        /// </summary>
        public NuzlolRunSummaryDto Summary { get; set; } = new NuzlolRunSummaryDto();

        /// <summary>
        /// Gets or sets the team (or, for a finished run, the champions that played most).
        /// </summary>
        public List<NuzlolChampion> Team { get; set; } = new List<NuzlolChampion>();

        /// <summary>
        /// Gets or sets the starter.
        /// </summary>
        public NuzlolChampion? Starter { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the run was created under an older version of the rules.
        /// </summary>
        public bool Outdated { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the run was won (Challenger reached).
        /// </summary>
        public bool Won { get; set; }
    }
}
