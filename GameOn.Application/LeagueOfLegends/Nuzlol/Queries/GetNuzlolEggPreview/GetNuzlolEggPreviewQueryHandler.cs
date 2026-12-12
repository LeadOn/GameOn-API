// <copyright file="GetNuzlolEggPreviewQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolEggPreview
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Common.Interfaces;
    using GameOn.External.DataDragon.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetNuzlolEggPreviewQueryHandler class.
    /// </summary>
    public class GetNuzlolEggPreviewQueryHandler : IRequestHandler<GetNuzlolEggPreviewQuery, NuzlolEggPreviewDto>
    {
        private readonly IApplicationDbContext context;
        private readonly IDataDragonService dataDragon;
        private readonly INuzlolTraitProvider traits;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetNuzlolEggPreviewQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="dataDragon">Data Dragon client.</param>
        /// <param name="traits">Champion positions and regions.</param>
        public GetNuzlolEggPreviewQueryHandler(IApplicationDbContext context, IDataDragonService dataDragon, INuzlolTraitProvider traits)
        {
            this.context = context;
            this.dataDragon = dataDragon;
            this.traits = traits;
        }

        /// <inheritdoc/>
        public async Task<NuzlolEggPreviewDto> Handle(GetNuzlolEggPreviewQuery request, CancellationToken cancellationToken)
        {
            var state = await this.context.NuzlolRuns
                .AsNoTracking()
                .Where(x => x.Id == request.RunId)
                .Select(x => x.State)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NuzlolEngineException("Run introuvable.", 404, NuzlolErrorCodes.RunNotFound);

            var run = NuzlolJson.ReadRun(state);
            var catalog = await this.dataDragon.GetCatalog(cancellationToken);
            var traits = await this.traits.Get(cancellationToken);
            return NuzlolEngine.EggPreview(run, request.Parents, traits, catalog);
        }
    }
}
