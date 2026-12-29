// <copyright file="GetLoLSeasonCatalogQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Queries.GetLoLSeasonCatalog
{
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetLoLSeasonCatalogQueryHandler class.
    /// </summary>
    public class GetLoLSeasonCatalogQueryHandler : IRequestHandler<GetLoLSeasonCatalogQuery, List<LoLSeason>>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetLoLSeasonCatalogQueryHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public GetLoLSeasonCatalogQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc />
        public async Task<List<LoLSeason>> Handle(GetLoLSeasonCatalogQuery request, CancellationToken cancellationToken)
            => await this.context.LeagueOfLegendsSeasons
                .AsNoTracking()
                .OrderByDescending(x => x.Id)
                .ToListAsync(cancellationToken);
    }
}
