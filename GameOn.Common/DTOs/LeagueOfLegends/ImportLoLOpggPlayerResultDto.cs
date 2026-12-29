// <copyright file="ImportLoLOpggPlayerResultDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// Outcome of importing OP.GG seasonal history for one League of Legends account.
    /// </summary>
    public class ImportLoLOpggPlayerResultDto
    {
        /// <summary>
        /// Gets or sets the GameOn! player ID.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the Riot ID queried (<c>Name#TAG</c>), null when missing.
        /// </summary>
        public string? RiotId { get; set; }

        /// <summary>
        /// Gets or sets the outcome (<c>imported</c>, <c>up_to_date</c>, <c>not_found</c>, <c>skipped_no_riot_id</c>, <c>failed</c>).
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many <c>LoLRankedSeason</c> rows were added or updated from OP.GG.
        /// </summary>
        public int SeasonsWritten { get; set; }

        /// <summary>
        /// Gets or sets how many <c>LeagueOfLegendsRankHistory</c> snapshots had their <c>SeasonId</c> filled.
        /// </summary>
        public int RankHistorySeasonIdsFilled { get; set; }

        /// <summary>
        /// Gets or sets the account's current-season main champion on OP.GG, when found.
        /// </summary>
        public string? MainChampionName { get; set; }

        /// <summary>
        /// Gets or sets games played on <see cref="MainChampionName"/>, when found.
        /// </summary>
        public int? MainChampionGames { get; set; }

        /// <summary>
        /// Gets or sets the regional ladder rank from OP.GG, when ranked.
        /// </summary>
        public int? LadderRank { get; set; }

        /// <summary>
        /// Gets or sets the total ranked accounts on the regional ladder from OP.GG, when known.
        /// </summary>
        public int? LadderTotal { get; set; }

        /// <summary>
        /// Gets or sets the error detail when <see cref="Status"/> is <c>failed</c>.
        /// </summary>
        public string? Error { get; set; }
    }
}
