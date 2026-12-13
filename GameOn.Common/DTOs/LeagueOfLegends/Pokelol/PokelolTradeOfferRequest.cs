// <copyright file="PokelolTradeOfferRequest.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// A trade offered to another player's run.
    /// </summary>
    public class PokelolTradeOfferRequest
    {
        /// <summary>
        /// Gets or sets the run asked.
        /// </summary>
        public int ToRunId { get; set; }

        /// <summary>
        /// Gets or sets the UID of the champion given.
        /// </summary>
        public string Give { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the UID of the champion asked.
        /// </summary>
        public string Want { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gold added.
        /// </summary>
        public int GiveGold { get; set; }

        /// <summary>
        /// Gets or sets the gold asked.
        /// </summary>
        public int WantGold { get; set; }
    }
}
