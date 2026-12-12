// <copyright file="CreatePokelolRunCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.CreatePokelolRun
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// CreatePokelolRunCommandHandler class.
    /// </summary>
    public class CreatePokelolRunCommandHandler : IRequestHandler<CreatePokelolRunCommand, PokelolRunDto>
    {
        private readonly IApplicationDbContext context;
        private readonly IPokelolRunService runs;
        private readonly IPokelolBaseKitProvider baseKits;
        private readonly IPokelolRunLock runLock;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="CreatePokelolRunCommandHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="runs">Run service.</param>
        /// <param name="baseKits">Base builds.</param>
        /// <param name="runLock">Run locks.</param>
        /// <param name="mediator">Mediator.</param>
        public CreatePokelolRunCommandHandler(IApplicationDbContext context, IPokelolRunService runs, IPokelolBaseKitProvider baseKits, IPokelolRunLock runLock, ISender mediator)
        {
            this.context = context;
            this.runs = runs;
            this.baseKits = baseKits;
            this.runLock = runLock;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<PokelolRunDto> Handle(CreatePokelolRunCommand request, CancellationToken cancellationToken)
        {
            var player = await PokelolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            if (string.IsNullOrEmpty(player.RiotGamesPUUID))
            {
                throw new PokelolEngineException("Renseigne d’abord ton Riot ID dans Paramètres : la run suit les games de ce compte.", 409, PokelolErrorCodes.RiotIdMissing);
            }

            var mode = PokelolRuleBook.NormMode(request.Request.Mode);

            // Run creation is serialised per player (negative keys never collide with a run ID): two clicks
            // would otherwise race for the same run number.
            using (await this.runLock.Acquire(-player.Id, cancellationToken))
            {
                var now = DateTime.UtcNow;

                // The columns only: the runs set aside below are read again under their own lock.
                var mine = await this.context.PokelolRuns
                    .AsNoTracking()
                    .Where(x => x.PlayerId == player.Id)
                    .Select(x => new { x.Id, x.Number, x.Mode, x.Status })
                    .ToListAsync(cancellationToken);

                var account = new PokelolAccount { Puuid = player.RiotGamesPUUID, RiotId = PokelolRunViews.PlayerRef(player).RiotId };
                var rank = await this.runs.CurrentRank(player.Id, mode, cancellationToken);
                var solo = mode == "normal" ? PokelolRanks.AbsLp(await this.runs.CurrentRank(player.Id, "solo", cancellationToken)) : null;
                var ctx = await this.runs.CreateContext(player.Id, player.RiotGamesPUUID, cancellationToken);
                if (ctx.Catalog.Champions.Count == 0)
                {
                    throw new PokelolEngineException("Data Dragon ne répond pas : impossible de tirer les starters pour l’instant.", 503);
                }

                // Only admins set rules; anyone else plays the default ones, whatever the request carries.
                var rules = request.IsAdmin ? request.Request.Rules : null;
                var run = PokelolEngine.CreateRun(ctx, player.Id, mine.Count == 0 ? 1 : mine.Max(x => x.Number) + 1, mode, rules, account, rank, solo);
                await this.baseKits.Fill(run, ctx, cancellationToken);

                // Several runs, one played per queue: a new run sets the one being played in its queue aside. Each is
                // read under its lock and the lock is held until the new run is saved with it: a game applied to it in
                // between would otherwise be overwritten by the document read before.
                var held = new List<IDisposable>();
                try
                {
                    foreach (var id in mine.Where(x => x.Mode == mode && x.Status is "starter" or "active" or "paused").Select(x => x.Id).Order())
                    {
                        held.Add(await this.runLock.Acquire(id, cancellationToken));
                        var current = await this.context.PokelolRuns.FirstAsync(x => x.Id == id, cancellationToken);
                        var state = PokelolJson.ReadRun(current.State);
                        if (state.Status is not "starter" and not "active" and not "paused")
                        {
                            continue;
                        }

                        PokelolEngine.ParkRun(state, now);
                        current.UndoState = null;
                        PokelolRunViews.WriteColumns(current, state, now);
                    }

                    var entity = new PokelolRun { PlayerId = player.Id, Number = run.Number, CreatedOn = now };
                    PokelolRunViews.WriteColumns(entity, run, now);
                    this.context.PokelolRuns.Add(entity);

                    // The rules just chosen become the ones offered for the next run.
                    var profile = await this.context.PokelolProfiles.FirstOrDefaultAsync(x => x.PlayerId == player.Id, cancellationToken);
                    if (profile is null)
                    {
                        profile = new PokelolProfile { PlayerId = player.Id };
                        this.context.PokelolProfiles.Add(profile);
                    }

                    profile.DefaultRules = PokelolJson.Write(run.Rules);
                    await this.context.SaveChangesAsync(cancellationToken);

                    // The document carries its own ID, known only once saved.
                    PokelolRunViews.WriteColumns(entity, run, now);
                    await this.context.SaveChangesAsync(cancellationToken);

                    return await this.runs.View(entity.Id, player.Id, cancellationToken);
                }
                finally
                {
                    foreach (var release in held)
                    {
                        release.Dispose();
                    }
                }
            }
        }
    }
}
