// <copyright file="UpdateAllValorantPlayerRanksCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Valorant.Players.Commands.UpdateAllValorantPlayerRanks
{
    using MediatR;

    /// <summary>
    /// UpdateAllValorantPlayerRanksCommand class.
    /// </summary>
    public class UpdateAllValorantPlayerRanksCommand : IRequest
    {
        /// <summary>
        /// Gets or sets a value indicating whether the refresh is skipped when a visitor refreshed the crew less
        /// than <see cref="Common.Players.Services.RefreshThrottle.CrewCooldown"/> ago. Set by the anonymous route
        /// for every caller but an admin, never by the job.
        /// </summary>
        public bool ApplyCooldown { get; set; }
    }
}