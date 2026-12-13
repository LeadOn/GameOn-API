// <copyright file="NuzlolTradeDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;

    /// <summary>
    /// A trade offer as one of its two runs sees it: what it gives, what it gets, and from whom.
    /// </summary>
    public class NuzlolTradeDto
    {
        /// <summary>
        /// Gets or sets the offer ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the status: pending, accepted, refused or cancelled.
        /// </summary>
        public string Status { get; set; } = "pending";

        /// <summary>
        /// Gets or sets a value indicating whether the offer was made to this run (it answers it) rather than by it.
        /// </summary>
        public bool Incoming { get; set; }

        /// <summary>
        /// Gets or sets when the offer was made (UTC).
        /// </summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>
        /// Gets or sets when it was answered (UTC).
        /// </summary>
        public DateTime? ResolvedOn { get; set; }

        /// <summary>
        /// Gets or sets the champion this run gives, null once it left the run.
        /// </summary>
        public NuzlolTradeChampionDto? Gives { get; set; }

        /// <summary>
        /// Gets or sets the gold this run gives.
        /// </summary>
        public int GivesGold { get; set; }

        /// <summary>
        /// Gets or sets the champion this run gets, null once it left the other run.
        /// </summary>
        public NuzlolTradeChampionDto? Gets { get; set; }

        /// <summary>
        /// Gets or sets the gold this run gets.
        /// </summary>
        public int GetsGold { get; set; }

        /// <summary>
        /// Gets or sets the other run's ID.
        /// </summary>
        public int OtherRunId { get; set; }

        /// <summary>
        /// Gets or sets the other run's number.
        /// </summary>
        public int OtherRunNumber { get; set; }

        /// <summary>
        /// Gets or sets the other run's player.
        /// </summary>
        public NuzlolPlayerRefDto OtherPlayer { get; set; } = new NuzlolPlayerRefDto();

        /// <summary>
        /// Gets or sets why a pending offer cannot be accepted now, in French; null when it can.
        /// </summary>
        public string? Problem { get; set; }
    }
}
