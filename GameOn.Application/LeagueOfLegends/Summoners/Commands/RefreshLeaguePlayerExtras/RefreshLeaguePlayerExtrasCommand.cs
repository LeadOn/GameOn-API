// <copyright file="RefreshLeaguePlayerExtrasCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Commands.RefreshLeaguePlayerExtras
{
    using MediatR;

    /// <summary>
    /// RefreshLeaguePlayerExtrasCommand class. Reads an account's champion mastery (champion-mastery-v4) and
    /// challenges (challenges-v1) from Riot and stores them. Run by <c>RefreshLeaguePlayerExtrasJob</c>.
    /// </summary>
    public class RefreshLeaguePlayerExtrasCommand : IRequest<bool>
    {
        /// <summary>
        /// Gets or sets the account (player) ID.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the French names of the titles, by item ID, read once for every account of a pass.
        /// Empty when Community Dragon could not be read: the account's title name then stays as it was.
        /// </summary>
        public IReadOnlyDictionary<string, string> TitleNames { get; set; } = new Dictionary<string, string>();
    }
}
