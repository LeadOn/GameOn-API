// <copyright file="GetPokelolAdminRunsQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolAdminRuns
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetPokelolAdminRunsQueryHandler class.
    /// </summary>
    public class GetPokelolAdminRunsQueryHandler : IRequestHandler<GetPokelolAdminRunsQuery, List<PokelolAdminRunDto>>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolAdminRunsQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        public GetPokelolAdminRunsQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc/>
        public async Task<List<PokelolAdminRunDto>> Handle(GetPokelolAdminRunsQuery request, CancellationToken cancellationToken)
        {
            // The documents stay in the database: a list needs the columns only.
            var rows = await this.context.PokelolRuns
                .AsNoTracking()
                .OrderByDescending(x => x.UpdatedOn)
                .Select(x => new
                {
                    Run = new PokelolRun
                    {
                        Id = x.Id,
                        PlayerId = x.PlayerId,
                        Number = x.Number,
                        Mode = x.Mode,
                        Status = x.Status,
                        Survived = x.Survived,
                        CreatedOn = x.CreatedOn,
                        UpdatedOn = x.UpdatedOn,
                        Player = x.Player,
                    },
                    HasUndo = x.UndoState != null,
                })
                .ToListAsync(cancellationToken);

            return rows.Select(x => PokelolAdminEdits.Row(x.Run, x.HasUndo)).ToList();
        }
    }
}
