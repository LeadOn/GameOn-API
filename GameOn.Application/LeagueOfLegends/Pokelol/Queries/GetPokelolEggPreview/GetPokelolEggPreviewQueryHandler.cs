// <copyright file="GetPokelolEggPreviewQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolEggPreview
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using GameOn.External.DataDragon.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetPokelolEggPreviewQueryHandler class.
    /// </summary>
    public class GetPokelolEggPreviewQueryHandler : IRequestHandler<GetPokelolEggPreviewQuery, PokelolEggPreviewDto>
    {
        private readonly IApplicationDbContext context;
        private readonly IDataDragonService dataDragon;
        private readonly IPokelolTraitProvider traits;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolEggPreviewQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="dataDragon">Data Dragon client.</param>
        /// <param name="traits">Champion positions and regions.</param>
        public GetPokelolEggPreviewQueryHandler(IApplicationDbContext context, IDataDragonService dataDragon, IPokelolTraitProvider traits)
        {
            this.context = context;
            this.dataDragon = dataDragon;
            this.traits = traits;
        }

        /// <inheritdoc/>
        public async Task<PokelolEggPreviewDto> Handle(GetPokelolEggPreviewQuery request, CancellationToken cancellationToken)
        {
            var state = await this.context.PokelolRuns
                .AsNoTracking()
                .Where(x => x.Id == request.RunId)
                .Select(x => x.State)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new PokelolEngineException("Run introuvable.", 404, PokelolErrorCodes.RunNotFound);

            var run = PokelolJson.ReadRun(state);
            var catalog = await this.dataDragon.GetCatalog(cancellationToken);
            var traits = await this.traits.Get(cancellationToken);
            return PokelolEngine.EggPreview(run, request.Parents, traits, catalog);
        }
    }
}
