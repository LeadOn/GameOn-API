// <copyright file="GetPokelolMeQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolMe
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// What PokeLoL knows about the signed-in player: their runs, the run being played, their default rules.
    /// </summary>
    public class GetPokelolMeQuery : IRequest<PokelolMeDto>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets a value indicating whether the player holds the gameon_admin role: anyone else is offered the default rules.
        /// </summary>
        public bool IsAdmin { get; set; }
    }
}
