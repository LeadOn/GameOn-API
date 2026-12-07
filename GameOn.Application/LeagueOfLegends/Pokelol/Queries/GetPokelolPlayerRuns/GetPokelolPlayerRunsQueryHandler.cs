// <copyright file="GetPokelolPlayerRunsQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolPlayerRuns
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetPokelolPlayerRunsQueryHandler class.
    /// </summary>
    public class GetPokelolPlayerRunsQueryHandler : IRequestHandler<GetPokelolPlayerRunsQuery, List<PokelolRunCardDto>>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolPlayerRunsQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        public GetPokelolPlayerRunsQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc/>
        public async Task<List<PokelolRunCardDto>> Handle(GetPokelolPlayerRunsQuery request, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var runs = await this.context.PokelolRuns
                .AsNoTracking()
                .Include(x => x.Player)
                .Where(x => x.PlayerId == request.PlayerId)
                .OrderByDescending(x => x.Number)
                .ToListAsync(cancellationToken);

            return runs.Select(x =>
            {
                var state = PokelolJson.ReadRun(x.State);
                state.Id = x.Id;
                return PokelolRunViews.Card(state, x.Player, now);
            }).ToList();
        }
    }
}
