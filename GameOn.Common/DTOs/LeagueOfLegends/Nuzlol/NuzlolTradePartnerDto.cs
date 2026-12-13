// <copyright file="NuzlolTradePartnerDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System.Collections.Generic;

    /// <summary>
    /// Another player's run a run may trade with: one in progress in the same queue.
    /// </summary>
    public class NuzlolTradePartnerDto
    {
        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets the run number.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets its player.
        /// </summary>
        public NuzlolPlayerRefDto Player { get; set; } = new NuzlolPlayerRefDto();

        /// <summary>
        /// Gets or sets the gold it has.
        /// </summary>
        public int Gold { get; set; }

        /// <summary>
        /// Gets or sets the valid games it waits before it may trade again (0: it may).
        /// </summary>
        public int TradeWait { get; set; }

        /// <summary>
        /// Gets or sets its living champions, team then PC.
        /// </summary>
        public List<NuzlolTradeChampionDto> Champions { get; set; } = new List<NuzlolTradeChampionDto>();
    }
}
