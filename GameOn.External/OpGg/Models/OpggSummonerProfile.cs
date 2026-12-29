// <copyright file="OpggSummonerProfile.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// Historical seasons, current-season peak, current queue W/L, ladder rank and top champions read from OP.GG
    /// for one League of Legends account.
    /// </summary>
    public class OpggSummonerProfile
    {
        /// <summary>
        /// Gets or sets past and current season rank entries (Solo/Duo and Flex).
        /// </summary>
        public List<OpggSeasonTierEntry> Seasons { get; set; } = new List<OpggSeasonTierEntry>();

        /// <summary>
        /// Gets or sets OP.GG's current season ID (from <c>current_season_high_tiers</c> or <c>most_champions</c>).
        /// </summary>
        public int? CurrentOpggSeasonId { get; set; }

        /// <summary>
        /// Gets or sets current-season ranked wins/losses keyed by OP.GG <c>game_type</c> (<c>SOLORANKED</c>, <c>FLEXRANKED</c>).
        /// </summary>
        public Dictionary<string, (int Wins, int Losses)> CurrentQueueRecords { get; set; } = new Dictionary<string, (int Wins, int Losses)>();

        /// <summary>
        /// Gets or sets the account's most played champions in the current season, most games first.
        /// </summary>
        public List<OpggChampionStat> MostChampions { get; set; } = new List<OpggChampionStat>();

        /// <summary>
        /// Gets or sets the account's regional ladder position, when ranked.
        /// </summary>
        public int? LadderRank { get; set; }

        /// <summary>
        /// Gets or sets the total ranked accounts on the regional ladder, when known.
        /// </summary>
        public int? LadderTotal { get; set; }
    }
}
