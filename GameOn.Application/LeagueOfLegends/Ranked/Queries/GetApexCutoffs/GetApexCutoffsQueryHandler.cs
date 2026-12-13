// <copyright file="GetApexCutoffsQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Queries.GetApexCutoffs
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetApexCutoffsQueryHandler class.
    /// </summary>
    public class GetApexCutoffsQueryHandler : IRequestHandler<GetApexCutoffsQuery, LoLApexDto?>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetApexCutoffsQueryHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public GetApexCutoffsQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc />
        public async Task<LoLApexDto?> Handle(GetApexCutoffsQuery request, CancellationToken cancellationToken)
        {
            var day = await this.context.LeagueOfLegendsApexCutoffs
                .AsNoTracking()
                .Where(x => x.QueueType == request.QueueType)
                .MaxAsync(x => (DateTime?)x.Day, cancellationToken);
            if (day is null)
            {
                return null;
            }

            var tiers = await this.context.LeagueOfLegendsApexCutoffs
                .AsNoTracking()
                .Where(x => x.QueueType == request.QueueType && x.Day == day)
                .ToListAsync(cancellationToken);

            return new LoLApexDto
            {
                Day = day.Value,
                QueueType = request.QueueType,
                Tiers = tiers
                    .OrderBy(x => LoLRankOrder.Score(x.Tier, null, null))
                    .Select(x => new LoLApexTierDto { Tier = x.Tier, Places = x.Places, MinLp = x.MinLp })
                    .ToList(),
            };
        }
    }
}
