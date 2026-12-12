// <copyright file="GetNuzlolAdminRunsQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolAdminRuns
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetNuzlolAdminRunsQueryHandler class.
    /// </summary>
    public class GetNuzlolAdminRunsQueryHandler : IRequestHandler<GetNuzlolAdminRunsQuery, List<NuzlolAdminRunDto>>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetNuzlolAdminRunsQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        public GetNuzlolAdminRunsQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc/>
        public async Task<List<NuzlolAdminRunDto>> Handle(GetNuzlolAdminRunsQuery request, CancellationToken cancellationToken)
        {
            // The documents stay in the database: a list needs the columns only.
            var rows = await this.context.NuzlolRuns
                .AsNoTracking()
                .OrderByDescending(x => x.UpdatedOn)
                .Select(x => new
                {
                    Run = new NuzlolRun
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

            return rows.Select(x => NuzlolAdminEdits.Row(x.Run, x.HasUndo)).ToList();
        }
    }
}
