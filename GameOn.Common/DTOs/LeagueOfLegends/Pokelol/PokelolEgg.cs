// <copyright file="PokelolEgg.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// An egg in the incubator.
    /// </summary>
    public class PokelolEgg
    {
        /// <summary>
        /// Gets or sets the egg ID within the run.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the rarity: common, rare or legend.
        /// </summary>
        public string Rarity { get; set; } = "common";

        /// <summary>
        /// Gets or sets the egg name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the goals to meet.
        /// </summary>
        public List<PokelolEggGoal> Goals { get; set; } = new List<PokelolEggGoal>();

        /// <summary>
        /// Gets or sets the status: incubating or hatched.
        /// </summary>
        public string Status { get; set; } = "incubating";

        /// <summary>
        /// Gets or sets when it was laid.
        /// </summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>
        /// Gets or sets the run game it was laid on.
        /// </summary>
        public int? CreatedGame { get; set; }

        /// <summary>
        /// Gets or sets when it hatched.
        /// </summary>
        public DateTime? HatchedOn { get; set; }

        /// <summary>
        /// Gets or sets the champion that hatched.
        /// </summary>
        public string? ResultUid { get; set; }

        /// <summary>
        /// Gets or sets the two champions of the run the egg fuses.
        /// </summary>
        public List<PokelolEggParent> Parents { get; set; } = new List<PokelolEggParent>();

        /// <summary>
        /// Gets or sets the positions it may hatch into (TOP, JUNGLE, MID, ADC, SUPPORT): the parents' main ones.
        /// </summary>
        public List<string> Roles { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the regions it may hatch into, by French name: the parents' ones.
        /// </summary>
        public List<string> Regions { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the numeric keys of the champions it may hatch into, as drawn when it was laid.
        /// Champions joining the run in the meantime are left out at hatching.
        /// </summary>
        public List<string> Pool { get; set; } = new List<string>();
    }
}
