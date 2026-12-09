// <copyright file="ImportCustomLoLGameOutcome.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Commands.ImportCustomLoLGame
{
    using GameOn.Common.DTOs.LeagueOfLegends;

    /// <summary>
    /// Why a custom game import was refused, or that it was not.
    /// </summary>
    public enum ImportCustomLoLGameStatus
    {
        /// <summary>
        /// Imported, or deliberately left as stored (see <see cref="ImportCustomLoLGameResultDto.Skipped"/>).
        /// </summary>
        Done,

        /// <summary>
        /// The payload is missing its game, IDs or participants.
        /// </summary>
        Invalid,

        /// <summary>
        /// The game is not a custom game: match-v5 serves it, and its data is richer than the client's.
        /// </summary>
        NotCustom,

        /// <summary>
        /// The signed-in user has no GameOn! player.
        /// </summary>
        PlayerNotFound,

        /// <summary>
        /// None of the signed-in player's accounts played the game.
        /// </summary>
        NotAParticipant,
    }

    /// <summary>
    /// ImportCustomLoLGameOutcome class.
    /// </summary>
    public class ImportCustomLoLGameOutcome
    {
        /// <summary>
        /// Gets or sets the status.
        /// </summary>
        public ImportCustomLoLGameStatus Status { get; set; }

        /// <summary>
        /// Gets or sets a message for a refusal (English, for the caller's logs).
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Gets or sets the import summary, when done.
        /// </summary>
        public ImportCustomLoLGameResultDto? Result { get; set; }
    }
}
