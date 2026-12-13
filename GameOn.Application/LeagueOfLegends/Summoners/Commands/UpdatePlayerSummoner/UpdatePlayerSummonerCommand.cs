// <copyright file="UpdatePlayerSummonerCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Commands.UpdatePlayerSummoner
{
    using GameOn.Domain;
    using MediatR;

    /// <summary>
    /// UpdatePlayerSummonerCommand class.
    /// </summary>
    public class UpdatePlayerSummonerCommand : IRequest<Player>
    {
        /// <summary>
        /// Gets or sets Player.
        /// </summary>
        public Player Player { get; set; } = new Player();

        /// <summary>
        /// Gets or sets a value indicating whether Riot is skipped when a visitor refreshed this account less than
        /// <see cref="Common.Players.Services.RefreshThrottle.PlayerCooldown"/> ago: the stored account is returned
        /// instead. Set by the anonymous route for every caller but an admin, never by jobs.
        /// </summary>
        public bool ApplyCooldown { get; set; }
    }
}
