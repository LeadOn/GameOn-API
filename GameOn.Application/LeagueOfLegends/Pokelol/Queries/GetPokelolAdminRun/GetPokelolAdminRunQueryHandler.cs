// <copyright file="GetPokelolAdminRunQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolAdminRun
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetPokelolAdminRunQueryHandler class.
    /// </summary>
    public class GetPokelolAdminRunQueryHandler : IRequestHandler<GetPokelolAdminRunQuery, PokelolAdminRunDocumentDto>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolAdminRunQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        public GetPokelolAdminRunQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc/>
        public async Task<PokelolAdminRunDocumentDto> Handle(GetPokelolAdminRunQuery request, CancellationToken cancellationToken)
        {
            var entity = await this.context.PokelolRuns
                .AsNoTracking()
                .Include(x => x.Player)
                .FirstOrDefaultAsync(x => x.Id == request.RunId, cancellationToken)
                ?? throw new PokelolEngineException("Run introuvable.", 404, PokelolErrorCodes.RunNotFound);

            var state = PokelolJson.ReadRun(entity.State);
            state.Id = entity.Id;
            state.PlayerId = entity.PlayerId;
            return PokelolAdminEdits.Document(entity, state);
        }
    }
}
