// <copyright file="UpsertLoLSeasonResult.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Commands.UpsertLoLSeason
{
    using GameOn.Domain;

    /// <summary>
    /// Outcome of <see cref="UpsertLoLSeasonCommand"/>.
    /// </summary>
    public enum UpsertLoLSeasonStatus
    {
        /// <summary>
        /// The season was created or updated.
        /// </summary>
        Saved,

        /// <summary>
        /// The payload was invalid (dates, ID, ranked season name).
        /// </summary>
        Invalid,
    }

    /// <summary>
    /// UpsertLoLSeasonResult class.
    /// </summary>
    public class UpsertLoLSeasonResult
    {
        /// <summary>
        /// Gets or sets the outcome status.
        /// </summary>
        public UpsertLoLSeasonStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the validation error message when <see cref="Status"/> is <see cref="UpsertLoLSeasonStatus.Invalid"/>.
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Gets or sets the saved season when <see cref="Status"/> is <see cref="UpsertLoLSeasonStatus.Saved"/>.
        /// </summary>
        public LoLSeason? Season { get; set; }
    }
}
