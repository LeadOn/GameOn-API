// <copyright file="OpggRankInfo.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Models
{
    using System;

    /// <summary>
    /// A tier/division/LP reading as OP.GG reports it for a season end or peak.
    /// </summary>
    public class OpggRankInfo
    {
        /// <summary>
        /// Gets or sets the tier (e.g. GOLD, DIAMOND, CHALLENGER).
        /// </summary>
        public string? Tier { get; set; }

        /// <summary>
        /// Gets or sets the numeric division (1 = I … 4 = IV, or 5 = V in legacy seasons; null for apex or S3).
        /// </summary>
        public int? Division { get; set; }

        /// <summary>
        /// Gets or sets the LP, when known.
        /// </summary>
        public int? Lp { get; set; }

        /// <summary>
        /// Gets or sets wins, when known.
        /// </summary>
        public int? Wins { get; set; }

        /// <summary>
        /// Gets or sets losses, when known.
        /// </summary>
        public int? Losses { get; set; }

        /// <summary>
        /// Gets or sets when OP.GG recorded this rank (UTC), when known.
        /// </summary>
        public DateTime? RecordedAtUtc { get; set; }
    }
}
