// <copyright file="EditPokelolRunCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.EditPokelolRun
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using GameOn.External.DataDragon.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// EditPokelolRunCommandHandler class.
    /// </summary>
    public class EditPokelolRunCommandHandler : IRequestHandler<EditPokelolRunCommand, PokelolAdminRunDocumentDto>
    {
        private readonly IApplicationDbContext context;
        private readonly IPokelolRunLock runLock;
        private readonly IDataDragonService dataDragon;

        /// <summary>
        /// Initializes a new instance of the <see cref="EditPokelolRunCommandHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="runLock">Run lock.</param>
        /// <param name="dataDragon">Data Dragon: the rune trees a changed rune page is checked against.</param>
        public EditPokelolRunCommandHandler(IApplicationDbContext context, IPokelolRunLock runLock, IDataDragonService dataDragon)
        {
            this.context = context;
            this.runLock = runLock;
            this.dataDragon = dataDragon;
        }

        /// <inheritdoc/>
        public async Task<PokelolAdminRunDocumentDto> Handle(EditPokelolRunCommand request, CancellationToken cancellationToken)
        {
            var edited = request.Request.State ?? throw new PokelolEngineException("Document de run manquant.");
            var catalog = await this.dataDragon.GetCatalog(cancellationToken);

            using (await this.runLock.Acquire(request.RunId, cancellationToken))
            {
                var entity = await this.context.PokelolRuns
                    .Include(x => x.Player)
                    .FirstOrDefaultAsync(x => x.Id == request.RunId, cancellationToken)
                    ?? throw new PokelolEngineException("Run introuvable.", 404, PokelolErrorCodes.RunNotFound);

                // A game applied or an action taken since the editor read the run would be wiped out.
                if (PokelolAdminEdits.Revision(entity.State) != request.Request.Revision)
                {
                    throw new PokelolEngineException("La run a changé depuis que tu l’as ouverte (une game, une action) : recharge-la avant de la modifier.", 409, PokelolErrorCodes.RunChanged);
                }

                var stored = PokelolJson.ReadRun(entity.State);
                stored.Id = entity.Id;
                stored.PlayerId = entity.PlayerId;
                stored.Number = entity.Number;
                stored.Mode = entity.Mode;

                var now = DateTime.UtcNow;
                PokelolAdminEdits.Settle(stored, edited, request.Request.Reason, now, catalog.Runes);

                if (PokelolAdminEdits.Playing.Contains(edited.Status) && !PokelolAdminEdits.Playing.Contains(entity.Status))
                {
                    // One run played per player and queue.
                    var other = await this.context.PokelolRuns
                        .AsNoTracking()
                        .Where(x => x.PlayerId == entity.PlayerId && x.Id != entity.Id && x.Mode == entity.Mode
                                    && (x.Status == "starter" || x.Status == "active" || x.Status == "paused"))
                        .Select(x => (int?)x.Number)
                        .FirstOrDefaultAsync(cancellationToken);
                    if (other is not null)
                    {
                        throw new PokelolEngineException($"La run #{other} est déjà jouée dans cette file : mets-la de côté ou termine-la d’abord.", 409, PokelolErrorCodes.QueueTaken);
                    }
                }

                // Undoing the last game would bring back the document from before the edit.
                entity.UndoState = null;
                PokelolRunViews.WriteColumns(entity, edited, now);
                await this.context.SaveChangesAsync(cancellationToken);

                return PokelolAdminEdits.Document(entity, edited);
            }
        }
    }
}
