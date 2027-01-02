// <copyright file="ImportLoLGamesCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Commands.ImportLoLGames
{
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using GameOn.Domain;
    using MediatR;

    /// <summary>
    /// Imports games from Riot. Answers <see cref="LoLGameImportStatus.Done"/> when every game is stored, or else the first
    /// failure met: a failure costs its own game only, unless it would hit the others too
    /// (<see cref="LoLGameImportFailure.StopsBatch"/>).
    /// </summary>
    public class ImportLoLGamesCommand : IRequest<LoLGameImportStatus>
    {
        /// <summary>
        /// Gets or sets list of matches IDs.
        /// </summary>
        public List<string> MatchIDs { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets Player.
        /// </summary>
        public Player Player { get; set; } = new Player();

        /// <summary>
        /// Gets or sets a value indicating whether <see cref="UpdateLoLGame.UpdateLoLGameCommand"/> should be executed for each newly imported match, to retrieve its details from Riot Games.
        /// </summary>
        public bool ExecuteUpdate { get; set; } = true;
    }
}
