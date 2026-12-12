// <copyright file="GetNuzlolAdminRunQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolAdminRun
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetNuzlolAdminRunQueryHandler class.
    /// </summary>
    public class GetNuzlolAdminRunQueryHandler : IRequestHandler<GetNuzlolAdminRunQuery, NuzlolAdminRunDocumentDto>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetNuzlolAdminRunQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        public GetNuzlolAdminRunQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc/>
        public async Task<NuzlolAdminRunDocumentDto> Handle(GetNuzlolAdminRunQuery request, CancellationToken cancellationToken)
        {
            var entity = await this.context.NuzlolRuns
                .AsNoTracking()
                .Include(x => x.Player)
                .FirstOrDefaultAsync(x => x.Id == request.RunId, cancellationToken)
                ?? throw new NuzlolEngineException("Run introuvable.", 404, NuzlolErrorCodes.RunNotFound);

            var state = NuzlolJson.ReadRun(entity.State);
            state.Id = entity.Id;
            state.PlayerId = entity.PlayerId;
            return NuzlolAdminEdits.Document(entity, state);
        }
    }
}
