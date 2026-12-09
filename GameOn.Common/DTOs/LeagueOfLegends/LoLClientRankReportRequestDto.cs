// <copyright file="LoLClientRankReportRequestDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLClientRankReportRequestDto class. The rank reading a player's League client took on each side of
    /// one ranked game.
    /// </summary>
    public class LoLClientRankReportRequestDto
    {
        /// <summary>
        /// Gets or sets the PUUID of the account signed in on the client. Must be one of the signed-in
        /// player's accounts (their main or one of their smurfs).
        /// </summary>
        public string Puuid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Riot ID ("Name#TAG") of the account signed in on the client. What identifies
        /// the account: the client's PUUID is not the form GameOn! stores.
        /// </summary>
        public string? RiotId { get; set; }

        /// <summary>
        /// Gets or sets the league-v4 queue type (RANKED_SOLO_5x5 or RANKED_FLEX_SR).
        /// </summary>
        public string QueueType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the reading taken before the game (at champion select or game start).
        /// </summary>
        public LoLClientRankReadingDto Before { get; set; } = new LoLClientRankReadingDto();

        /// <summary>
        /// Gets or sets the reading taken after the game, once the counters moved.
        /// </summary>
        public LoLClientRankReadingDto After { get; set; } = new LoLClientRankReadingDto();
    }
}
