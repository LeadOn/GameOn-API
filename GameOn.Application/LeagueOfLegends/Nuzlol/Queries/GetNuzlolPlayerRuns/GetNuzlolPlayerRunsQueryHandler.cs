// <copyright file="GetNuzlolPlayerRunsQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolPlayerRuns
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetNuzlolPlayerRunsQueryHandler class.
    /// </summary>
    public class GetNuzlolPlayerRunsQueryHandler : IRequestHandler<GetNuzlolPlayerRunsQuery, List<NuzlolRunCardDto>>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetNuzlolPlayerRunsQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        public GetNuzlolPlayerRunsQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc/>
        public async Task<List<NuzlolRunCardDto>> Handle(GetNuzlolPlayerRunsQuery request, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var runs = await this.context.NuzlolRuns
                .AsNoTracking()
                .Include(x => x.Player)
                .Where(x => x.PlayerId == request.PlayerId)
                .OrderByDescending(x => x.Number)
                .ToListAsync(cancellationToken);

            return runs.Select(x =>
            {
                var state = NuzlolJson.ReadRun(x.State);
                state.Id = x.Id;
                return NuzlolRunViews.Card(state, x.Player, now);
            }).ToList();
        }
    }
}
