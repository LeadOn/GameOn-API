// <copyright file="LoLGameImportFailure.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Services
{
    /// <summary>
    /// What the API answers when a game could not be read from Riot. The status tells a client whether to try again
    /// (JungleDiff gives up on any 4xx but 401, 408, 425 and 429), and the code is a contract with the fronts: add
    /// codes, never rename one.
    /// </summary>
    /// <param name="StatusCode">HTTP status.</param>
    /// <param name="Code">Machine-readable code.</param>
    /// <param name="Message">Message for the player, in French.</param>
    public sealed record LoLGameImportFailure(int StatusCode, string Code, string Message)
    {
        /// <summary>
        /// Riot refuses this game for good.
        /// </summary>
        public const string RiotRefused = "riot_refused";

        /// <summary>
        /// Riot refused, possibly because of the key.
        /// </summary>
        public const string RiotKeyUnconfirmed = "riot_key_unconfirmed";

        /// <summary>
        /// Riot does not serve this game yet.
        /// </summary>
        public const string RiotNotAvailableYet = "riot_not_available_yet";

        /// <summary>
        /// Riot's quota is used up.
        /// </summary>
        public const string RiotRateLimited = "riot_rate_limited";

        /// <summary>
        /// Riot is down or unreachable.
        /// </summary>
        public const string RiotUnavailable = "riot_unavailable";

        /// <summary>
        /// Gets the answer to a game that could not be read from Riot.
        /// </summary>
        /// <param name="status">What became of the game.</param>
        /// <returns>The answer, or null when Riot did not fail (<see cref="LoLGameImportStatus.Done"/>, <see cref="LoLGameImportStatus.NotStored"/>).</returns>
        public static LoLGameImportFailure? For(LoLGameImportStatus status)
            => status switch
            {
                LoLGameImportStatus.Done or LoLGameImportStatus.NotStored => null,
                LoLGameImportStatus.Refused => new(422, RiotRefused, "Riot refuse de donner cette partie : elle ne peut pas être importée."),
                LoLGameImportStatus.KeyUnconfirmed => new(503, RiotKeyUnconfirmed, "Riot a refusé la demande, sans certitude que cette partie soit en cause : réessaie plus tard."),
                LoLGameImportStatus.NotAvailableYet => new(503, RiotNotAvailableYet, "Riot ne propose pas encore cette partie : réessaie dans quelques minutes."),
                LoLGameImportStatus.RateLimited => new(429, RiotRateLimited, "Trop de demandes envoyées à Riot : réessaie dans quelques minutes."),
                _ => new(503, RiotUnavailable, "Riot ne répond pas correctement pour le moment : réessaie plus tard."),
            };

        /// <summary>
        /// Whether the other games of a batch would meet the same failure: a key or a network problem is not about one
        /// game. Any other failure only costs its own game.
        /// </summary>
        /// <param name="status">What became of a game of the batch.</param>
        /// <returns>True when the batch has to stop there.</returns>
        public static bool StopsBatch(LoLGameImportStatus status)
            => status is LoLGameImportStatus.RateLimited or LoLGameImportStatus.KeyUnconfirmed or LoLGameImportStatus.Unreachable;
    }
}
