// <copyright file="EditNuzlolRunCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.EditNuzlolRun
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Common.Interfaces;
    using GameOn.External.DataDragon.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// EditNuzlolRunCommandHandler class.
    /// </summary>
    public class EditNuzlolRunCommandHandler : IRequestHandler<EditNuzlolRunCommand, NuzlolAdminRunDocumentDto>
    {
        private readonly IApplicationDbContext context;
        private readonly INuzlolRunLock runLock;
        private readonly IDataDragonService dataDragon;

        /// <summary>
        /// Initializes a new instance of the <see cref="EditNuzlolRunCommandHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="runLock">Run lock.</param>
        /// <param name="dataDragon">Data Dragon: the rune trees a changed rune page is checked against.</param>
        public EditNuzlolRunCommandHandler(IApplicationDbContext context, INuzlolRunLock runLock, IDataDragonService dataDragon)
        {
            this.context = context;
            this.runLock = runLock;
            this.dataDragon = dataDragon;
        }

        /// <inheritdoc/>
        public async Task<NuzlolAdminRunDocumentDto> Handle(EditNuzlolRunCommand request, CancellationToken cancellationToken)
        {
            var edited = request.Request.State ?? throw new NuzlolEngineException("Document de run manquant.");
            var catalog = await this.dataDragon.GetCatalog(cancellationToken);

            using (await this.runLock.Acquire(request.RunId, cancellationToken))
            {
                var entity = await this.context.NuzlolRuns
                    .Include(x => x.Player)
                    .FirstOrDefaultAsync(x => x.Id == request.RunId, cancellationToken)
                    ?? throw new NuzlolEngineException("Run introuvable.", 404, NuzlolErrorCodes.RunNotFound);

                // A game applied or an action taken since the editor read the run would be wiped out.
                if (NuzlolAdminEdits.Revision(entity.State) != request.Request.Revision)
                {
                    throw new NuzlolEngineException("La run a changé depuis que tu l’as ouverte (une game, une action) : recharge-la avant de la modifier.", 409, NuzlolErrorCodes.RunChanged);
                }

                var stored = NuzlolJson.ReadRun(entity.State);
                stored.Id = entity.Id;
                stored.PlayerId = entity.PlayerId;
                stored.Number = entity.Number;
                stored.Mode = entity.Mode;

                var now = DateTime.UtcNow;
                NuzlolAdminEdits.Settle(stored, edited, request.Request.Reason, now, catalog.Runes);

                if (NuzlolAdminEdits.Playing.Contains(edited.Status) && !NuzlolAdminEdits.Playing.Contains(entity.Status))
                {
                    // One run played per player and queue.
                    var other = await this.context.NuzlolRuns
                        .AsNoTracking()
                        .Where(x => x.PlayerId == entity.PlayerId && x.Id != entity.Id && x.Mode == entity.Mode
                                    && (x.Status == "starter" || x.Status == "active" || x.Status == "paused"))
                        .Select(x => (int?)x.Number)
                        .FirstOrDefaultAsync(cancellationToken);
                    if (other is not null)
                    {
                        throw new NuzlolEngineException($"La run #{other} est déjà jouée dans cette file : mets-la de côté ou termine-la d’abord.", 409, NuzlolErrorCodes.QueueTaken);
                    }
                }

                // Undoing the last game would bring back the document from before the edit.
                entity.UndoState = null;
                NuzlolRunViews.WriteColumns(entity, edited, now);
                await this.context.SaveChangesAsync(cancellationToken);

                return NuzlolAdminEdits.Document(entity, edited);
            }
        }
    }
}
