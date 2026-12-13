// <copyright file="UpdateRankedSeasonResult.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Commands.UpdateRankedSeason
{
    using GameOn.Common.DTOs.LeagueOfLegends;

    /// <summary>
    /// Why an admin's season correction was refused, or that it was not.
    /// </summary>
    public enum UpdateRankedSeasonStatus
    {
        /// <summary>
        /// Written (or removed, both sides left empty).
        /// </summary>
        Updated,

        /// <summary>
        /// The account or the season does not exist.
        /// </summary>
        NotFound,

        /// <summary>
        /// The queue, a tier, a division or the LP are unreadable.
        /// </summary>
        Invalid,
    }

    /// <summary>
    /// UpdateRankedSeasonResult class.
    /// </summary>
    public class UpdateRankedSeasonResult
    {
        /// <summary>
        /// Gets or sets the status.
        /// </summary>
        public UpdateRankedSeasonStatus Status { get; set; }

        /// <summary>
        /// Gets or sets a message for a refusal (English).
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Gets or sets the account's seasons once written.
        /// </summary>
        public LoLRankedSeasonsDto? Seasons { get; set; }
    }
}
