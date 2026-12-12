// <copyright file="NuzlolEngineException.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Engine
{
    using System;

    /// <summary>
    /// A NuzLoL action refused (not enough gold, perk not unlocked, run not found, not your run...). Its message
    /// is French and meant for the player: the API answers it with <see cref="StatusCode"/> and the message as is.
    /// </summary>
    public class NuzlolEngineException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="NuzlolEngineException"/> class, refused by the rules (400).
        /// </summary>
        /// <param name="message">Message shown to the player, in French.</param>
        public NuzlolEngineException(string message)
            : this(message, 400)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="NuzlolEngineException"/> class.
        /// </summary>
        /// <param name="message">Message shown to the player, in French.</param>
        /// <param name="statusCode">HTTP status the API answers with (400, 403, 404, 409).</param>
        /// <param name="code">Machine-readable code (<see cref="NuzlolErrorCodes"/>); null takes the status's.</param>
        public NuzlolEngineException(string message, int statusCode, string? code = null)
            : base(message)
        {
            this.StatusCode = statusCode;
            this.Code = code ?? NuzlolErrorCodes.ForStatus(statusCode);
        }

        /// <summary>
        /// Gets the HTTP status the API answers with.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// Gets the machine-readable code the API answers with beside the message (<see cref="NuzlolErrorCodes"/>).
        /// </summary>
        public string Code { get; }
    }
}
