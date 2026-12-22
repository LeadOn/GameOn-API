// <copyright file="GetPokelolAccessQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolAccess
{
    using GameOn.Common.DTOs;
    using MediatR;

    /// <summary>
    /// GetPokelolAccessQuery class. Whether the signed-in user is a player allowed to use PokeLoL.
    /// </summary>
    public class GetPokelolAccessQuery : IRequest<bool>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = null!;
    }
}
