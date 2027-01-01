// <copyright file="LoLGameImportStatus.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Services
{
    /// <summary>
    /// What became of a game asked from Riot's match-v5.
    /// </summary>
    public enum LoLGameImportStatus
    {
        /// <summary>
        /// The game is stored, by this import or an earlier one.
        /// </summary>
        Done,

        /// <summary>
        /// An update was asked for a game that is not in the database.
        /// </summary>
        NotStored,

        /// <summary>
        /// Riot refuses this very game while it serves others with the same key: asking again is pointless.
        /// </summary>
        Refused,

        /// <summary>
        /// Riot refused, and nothing proves that the key is not the cause.
        /// </summary>
        KeyUnconfirmed,

        /// <summary>
        /// Riot does not know the game (yet: match-v5 serves it a minute or two after it ends).
        /// </summary>
        NotAvailableYet,

        /// <summary>
        /// The key has used up its quota.
        /// </summary>
        RateLimited,

        /// <summary>
        /// Riot answered with an error of its own.
        /// </summary>
        RiotError,

        /// <summary>
        /// Riot could not be reached, or did not answer in time.
        /// </summary>
        Unreachable,
    }
}
