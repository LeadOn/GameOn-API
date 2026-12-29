// <copyright file="OpggSeasonTierEntry.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Models
{
    /// <summary>
    /// One season and queue entry as OP.GG reports it (end-of-season rank and/or peak rank).
    /// </summary>
    public class OpggSeasonTierEntry
    {
        /// <summary>
        /// Gets or sets OP.GG's internal season ID (not Riot's; mapped by <c>LoLOpggSeasonMapper</c>).
        /// </summary>
        public int OpggSeasonId { get; set; }

        /// <summary>
        /// Gets or sets OP.GG's queue name (<c>SOLORANKED</c> or <c>FLEXRANKED</c>).
        /// </summary>
        public string GameType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether this entry comes from the currently running season.
        /// </summary>
        public bool IsCurrentSeason { get; set; }

        /// <summary>
        /// Gets or sets the rank at the end of the season (null for the current season).
        /// </summary>
        public OpggRankInfo? EndRank { get; set; }

        /// <summary>
        /// Gets or sets the highest rank reached in the season, when OP.GG recorded it.
        /// </summary>
        public OpggRankInfo? PeakRank { get; set; }
    }
}
