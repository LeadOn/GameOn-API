// <copyright file="PokelolWheel.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A capture wheel, opened by a won capture game.
    /// </summary>
    public class PokelolWheel
    {
        /// <summary>
        /// Gets or sets the wheel ID within the run.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind of wheel: capture (champions never faced), or any (every one never faced is
        /// already in the run, so every champion not in it).
        /// </summary>
        public string Kind { get; set; } = "capture";

        /// <summary>
        /// Gets or sets the run game that opened it.
        /// </summary>
        public int GameNo { get; set; }

        /// <summary>
        /// Gets or sets when it opened.
        /// </summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>
        /// Gets or sets the status: ready, spun, done or released.
        /// </summary>
        public string Status { get; set; } = "ready";

        /// <summary>
        /// Gets or sets every champion never faced, not already in the run.
        /// </summary>
        public List<PokelolWheelCandidate> Candidates { get; set; } = new List<PokelolWheelCandidate>();

        /// <summary>
        /// Gets or sets the index of the candidate it landed on.
        /// </summary>
        public int? Winner { get; set; }

        /// <summary>
        /// Gets or sets what it landed on.
        /// </summary>
        public PokelolWheelResult? Result { get; set; }

        /// <summary>
        /// Gets or sets the champion the capture created.
        /// </summary>
        public string? ResultUid { get; set; }

        /// <summary>
        /// Gets or sets how many rerolls were used.
        /// </summary>
        public int Rerolls { get; set; }

        /// <summary>
        /// Gets or sets when it was spun.
        /// </summary>
        public DateTime? SpunOn { get; set; }
    }
}
