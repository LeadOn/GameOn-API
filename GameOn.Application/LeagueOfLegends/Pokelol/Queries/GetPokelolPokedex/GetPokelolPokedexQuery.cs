// <copyright file="GetPokelolPokedexQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolPokedex
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// A player's Pokédex: every champion they had, over all their runs.
    /// </summary>
    public class GetPokelolPokedexQuery : IRequest<PokelolPokedexDto?>
    {
        /// <summary>
        /// Gets or sets the player ID.
        /// </summary>
        public int PlayerId { get; set; }
    }
}
