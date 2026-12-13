// <copyright file="LoLMatchIdFormat.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Services
{
    using System.Text.RegularExpressions;

    /// <summary>
    /// Shape of a Riot match ID (<c>EUW1_7412345678</c>): a platform then the game ID. Checked before a match ID sent
    /// by a client is stored, so that free text never reaches the bounded <c>match_id</c> column.
    /// </summary>
    public static partial class LoLMatchIdFormat
    {
        /// <summary>
        /// Whether a value has the shape of a Riot match ID.
        /// </summary>
        /// <param name="matchId">Value to check.</param>
        /// <returns>True for a well-formed match ID.</returns>
        public static bool IsValid(string? matchId)
            => !string.IsNullOrWhiteSpace(matchId) && MatchIdPattern().IsMatch(matchId);

        [GeneratedRegex("^[A-Za-z0-9]{2,10}_[0-9]{1,20}$")]
        private static partial Regex MatchIdPattern();
    }
}
