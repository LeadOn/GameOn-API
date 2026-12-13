// <copyright file="UpdateValorantPlayerCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Valorant.Players.Commands.UpdateValorantPlayer
{
    using GameOn.Common.DTOs;
    using GameOn.Domain;
    using MediatR;

    /// <summary>
    /// UpdateValorantPlayerCommand class.
    /// </summary>
    public class UpdateValorantPlayerCommand : IRequest<PlayerDto>
    {
        /// <summary>
        /// Gets or sets the player to refresh.
        /// </summary>
        public Player Player { get; set; } = new Player();

        /// <summary>
        /// Gets or sets a value indicating whether HenrikDev is skipped when a visitor refreshed this account less
        /// than <see cref="Common.Players.Services.RefreshThrottle.PlayerCooldown"/> ago: the stored account is
        /// returned instead. Set by the anonymous route for every caller but an admin, never by jobs.
        /// </summary>
        public bool ApplyCooldown { get; set; }
    }
}