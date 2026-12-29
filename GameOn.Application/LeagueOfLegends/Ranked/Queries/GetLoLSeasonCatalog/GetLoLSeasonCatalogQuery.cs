// <copyright file="GetLoLSeasonCatalogQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Queries.GetLoLSeasonCatalog
{
    using GameOn.Domain;
    using MediatR;

    /// <summary>
    /// GetLoLSeasonCatalogQuery class. Lists every season/split in the <see cref="LoLSeason"/> catalogue.
    /// </summary>
    public class GetLoLSeasonCatalogQuery : IRequest<List<LoLSeason>>
    {
    }
}
