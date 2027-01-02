// <copyright file="ILoLMatchFetcher.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Services
{
    /// <summary>
    /// Reads a game from Riot, and says what a failure means for it.
    /// </summary>
    public interface ILoLMatchFetcher
    {
        /// <summary>
        /// Reads a game and its timeline from match-v5. Writes nothing.
        /// </summary>
        /// <param name="matchId">Riot match ID.</param>
        /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
        /// <returns>The game, or why it could not be read.</returns>
        Task<LoLMatchFetch> Fetch(string matchId, CancellationToken cancellationToken);
    }
}
