// <copyright file="ImportLoLOpggSeasonsResultDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// Summary of an admin OP.GG seasonal history import pass.
    /// </summary>
    public class ImportLoLOpggSeasonsResultDto
    {
        /// <summary>
        /// Gets or sets how many accounts were processed.
        /// </summary>
        public int PlayersScanned { get; set; }

        /// <summary>
        /// Gets or sets how many accounts were found on OP.GG.
        /// </summary>
        public int PlayersFound { get; set; }

        /// <summary>
        /// Gets or sets total <c>LoLRankedSeason</c> rows added or updated across all accounts.
        /// </summary>
        public int SeasonsWritten { get; set; }

        /// <summary>
        /// Gets or sets total <c>LeagueOfLegendsRankHistory</c> rows whose <c>SeasonId</c> was filled.
        /// </summary>
        public int RankHistorySeasonIdsFilled { get; set; }

        /// <summary>
        /// Gets or sets per-account details.
        /// </summary>
        public List<ImportLoLOpggPlayerResultDto> Players { get; set; } = new List<ImportLoLOpggPlayerResultDto>();
    }
}
