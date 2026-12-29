// <copyright file="UpgradePokelolRunCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.UpgradePokelolRun
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// UpgradePokelolRunCommandHandler class.
    /// </summary>
    public class UpgradePokelolRunCommandHandler : IRequestHandler<UpgradePokelolRunCommand, PokelolAdminRunUpgradeResultDto>
    {
        private readonly IApplicationDbContext context;
        private readonly IPokelolRunLock runLock;
        private readonly IPokelolRunService runs;
        private readonly IPokelolTraitProvider traits;
        private readonly IPokelolBaseKitProvider baseKits;

        /// <summary>
        /// Initializes a new instance of the <see cref="UpgradePokelolRunCommandHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="runLock">Run lock.</param>
        /// <param name="runs">Run service.</param>
        /// <param name="traits">Champion positions and regions, needed when converting incubating eggs.</param>
        /// <param name="baseKits">Base build provider, so upgraded shinies without a recorded kit get one.</param>
        public UpgradePokelolRunCommandHandler(
            IApplicationDbContext context,
            IPokelolRunLock runLock,
            IPokelolRunService runs,
            IPokelolTraitProvider traits,
            IPokelolBaseKitProvider baseKits)
        {
            this.context = context;
            this.runLock = runLock;
            this.runs = runs;
            this.traits = traits;
            this.baseKits = baseKits;
        }

        /// <inheritdoc/>
        public async Task<PokelolAdminRunUpgradeResultDto> Handle(UpgradePokelolRunCommand request, CancellationToken cancellationToken)
        {
            var payload = request.Request ?? new PokelolAdminRunUpgradeRequest();
            var targetVersion = payload.TargetVersion ?? PokelolEngine.CurrentVersion;

            // Load champion traits before acquiring the run lock (external HTTP call when cache is cold).
            var traits = targetVersion >= PokelolEngine.RulesV6
                ? await this.traits.Get(cancellationToken)
                : null;

            using (await this.runLock.Acquire(request.RunId, cancellationToken))
            {
                var entity = await this.context.PokelolRuns
                    .Include(x => x.Player)
                    .FirstOrDefaultAsync(x => x.Id == request.RunId, cancellationToken)
                    ?? throw new PokelolEngineException("Run introuvable.", 404, PokelolErrorCodes.RunNotFound);

                // Optional optimistic concurrency guard when called from the admin run editor.
                if (!string.IsNullOrWhiteSpace(payload.Revision) && PokelolAdminEdits.Revision(entity.State) != payload.Revision)
                {
                    throw new PokelolEngineException("La run a changé depuis que tu l’as ouverte (une game, une action) : recharge-la avant de la migrer.", 409, PokelolErrorCodes.RunChanged);
                }

                var run = PokelolRunService.Read(entity);
                var ctx = await this.runs.CreateContext(entity.PlayerId, run.Account?.Puuid, cancellationToken);
                ctx.Traits = traits;

                var fromVersion = run.Version;
                var goldBefore = run.Gold;

                var changes = PokelolEngine.UpgradeVersion(run, targetVersion, ctx, payload.Reason);

                // Fill base builds for any living shiny (or newly hatched egg champion) now subject to normal build rules.
                if (await this.baseKits.Fill(run, ctx, cancellationToken))
                {
                    changes.Add("Builds de base attribués aux champions sans kit enregistré");
                }

                // Undoing the last game would bring back the document from before the upgrade.
                entity.UndoState = null;
                PokelolRunViews.WriteColumns(entity, run, ctx.Now);
                await this.context.SaveChangesAsync(cancellationToken);

                var doc = PokelolAdminEdits.Document(entity, run);
                return new PokelolAdminRunUpgradeResultDto
                {
                    Id = doc.Id,
                    Player = doc.Player,
                    Number = doc.Number,
                    Mode = doc.Mode,
                    Status = doc.Status,
                    Survived = doc.Survived,
                    CreatedOn = doc.CreatedOn,
                    UpdatedOn = doc.UpdatedOn,
                    HasUndo = doc.HasUndo,
                    Revision = doc.Revision,
                    State = doc.State,
                    FromVersion = fromVersion,
                    ToVersion = run.Version,
                    GoldBefore = goldBefore,
                    GoldAfter = run.Gold,
                    Changes = changes,
                };
            }
        }
    }
}
