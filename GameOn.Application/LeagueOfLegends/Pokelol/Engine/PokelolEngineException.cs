// <copyright file="PokelolEngineException.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;

    /// <summary>
    /// A PokeLoL action refused (not enough gold, perk not unlocked, run not found, not your run...). Its message
    /// is French and meant for the player: the API answers it with <see cref="StatusCode"/> and the message as is.
    /// </summary>
    public class PokelolEngineException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PokelolEngineException"/> class, refused by the rules (400).
        /// </summary>
        /// <param name="message">Message shown to the player, in French.</param>
        public PokelolEngineException(string message)
            : this(message, 400)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PokelolEngineException"/> class.
        /// </summary>
        /// <param name="message">Message shown to the player, in French.</param>
        /// <param name="statusCode">HTTP status the API answers with (400, 403, 404, 409).</param>
        /// <param name="code">Machine-readable code (<see cref="PokelolErrorCodes"/>); null takes the status's.</param>
        public PokelolEngineException(string message, int statusCode, string? code = null)
            : base(message)
        {
            this.StatusCode = statusCode;
            this.Code = code ?? PokelolErrorCodes.ForStatus(statusCode);
        }

        /// <summary>
        /// Gets the HTTP status the API answers with.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// Gets the machine-readable code the API answers with beside the message (<see cref="PokelolErrorCodes"/>).
        /// </summary>
        public string Code { get; }
    }
}
