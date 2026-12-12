// <copyright file="GetPokelolGameLinksQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolGameLinks
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// The PokeLoL runs that recorded some crew games: the history's badges and the match page's band.
    /// </summary>
    public class GetPokelolGameLinksQuery : IRequest<List<PokelolGameLinkDto>>
    {
        /// <summary>
        /// Gets or sets the match IDs (at most 50 are read).
        /// </summary>
        public List<string> MatchIds { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the LoL account to keep to, or null for every crew account in those games.
        /// </summary>
        public int? PlayerId { get; set; }
    }
}
