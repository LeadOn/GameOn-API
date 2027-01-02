// <copyright file="UpdateLoLGameCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Commands.UpdateLoLGame
{
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using MediatR;

    /// <summary>
    /// UpdateLoLGameCommand class.
    /// </summary>
    public class UpdateLoLGameCommand : IRequest<LoLGameImportStatus>
    {
        /// <summary>
        /// Gets or sets Match ID.
        /// </summary>
        public string MatchId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether a game missing from the database is stored once Riot has served it.
        /// When false, it is answered as <see cref="LoLGameImportStatus.NotStored"/> without asking Riot.
        /// </summary>
        public bool CreateIfMissing { get; set; }
    }
}
