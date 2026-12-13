// <copyright file="PokelolTradePartnerDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// Another player's run a run may trade with: one in progress in the same queue.
    /// </summary>
    public class PokelolTradePartnerDto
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
        public PokelolPlayerRefDto Player { get; set; } = new PokelolPlayerRefDto();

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
        public List<PokelolTradeChampionDto> Champions { get; set; } = new List<PokelolTradeChampionDto>();
    }
}
