// <copyright file="ActOnPokelolRunCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.ActOnPokelolRun
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// ActOnPokelolRunCommandHandler class.
    /// </summary>
    public class ActOnPokelolRunCommandHandler : IRequestHandler<ActOnPokelolRunCommand, PokelolActionResultDto>
    {
        private readonly IPokelolRunService runs;
        private readonly IPokelolTraitProvider traits;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="ActOnPokelolRunCommandHandler"/> class.
        /// </summary>
        /// <param name="runs">Run service.</param>
        /// <param name="traits">Champion positions and regions, for eggs.</param>
        /// <param name="mediator">Mediator.</param>
        public ActOnPokelolRunCommandHandler(IPokelolRunService runs, IPokelolTraitProvider traits, ISender mediator)
        {
            this.runs = runs;
            this.traits = traits;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<PokelolActionResultDto> Handle(ActOnPokelolRunCommand request, CancellationToken cancellationToken)
        {
            var player = await PokelolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            var p = request.Request;

            if (request.Action == "rules" && !request.IsAdmin)
            {
                throw new PokelolEngineException("Seuls les admins peuvent modifier les règles d’une run.", 403);
            }

            if (request.Action == "undo")
            {
                return await this.runs.Undo(request.RunId, player.Id, cancellationToken);
            }

            // Anything drawn at random (a wheel, a shop egg, an evolution, a chest) drops the undo point: undoing the game before it
            // would otherwise buy a free redraw.
            // Setting a run aside or taking it back moves another run too: undoing one half would leave two runs
            // played in the same queue.
            var keepUndo = request.Action is not "wheel-spin" and not "buy" and not "use" and not "evolve" and not "loot-open" and not "park" and not "activate";

            if (request.Action == "activate")
            {
                // One run played per queue: the one played until now is set aside first.
                await this.runs.ParkOthers(request.RunId, player.Id, cancellationToken);
            }

            // An egg fuses on positions and regions read from outside: loaded before the run's lock is taken.
            var traits = request.Action == "daycare" || (request.Action == "buy" && p.Item is not null && p.Item.StartsWith("egg_", StringComparison.Ordinal))
                ? await this.traits.Get(cancellationToken)
                : null;

            Func<PokelolRunState, PokelolContext, PokelolOutcome> action = request.Action switch
            {
                "starter" => (run, ctx) => PokelolEngine.ChooseStarter(run, p.Index ?? -1, p.Nickname, ctx.Now),
                "pause" => (run, ctx) => PokelolEngine.PauseRun(run, ctx.Now),
                "resume" => (run, ctx) => PokelolEngine.ResumeRun(run, ctx.Now),
                "abandon" => (run, ctx) => PokelolEngine.AbandonRun(run, ctx.Now),
                "park" => (run, ctx) => PokelolEngine.ParkRun(run, ctx.Now),
                "activate" => (run, ctx) => PokelolEngine.ActivateRun(run, ctx.Now),
                "rules" => (run, ctx) => PokelolEngine.UpdateRules(run, p.Rules ?? throw new PokelolEngineException("Règles manquantes."), ctx.Now),
                "wheel-spin" => (run, ctx) =>
                {
                    PokelolEngine.SpinWheel(run, Required(p.WheelId, "Roue"), ctx, p.Reroll);
                    return new PokelolOutcome();
                },
                "wheel-confirm" => (run, ctx) => PokelolEngine.ConfirmWheel(run, Required(p.WheelId, "Roue"), p.Nickname, ctx.Now),
                "rename" => (run, ctx) => PokelolEngine.RenameChampion(run, Required(p.Uid, "Champion"), p.Nickname),
                "move" => (run, ctx) => PokelolEngine.MoveChampion(run, Required(p.Uid, "Champion"), Required(p.To, "Destination"), ctx.Now),
                "order" => (run, ctx) => PokelolEngine.OrderChampions(run, Required(p.To, "Liste"), p.Order ?? throw new PokelolEngineException("Ordre manquant.")),
                "order-items" => (run, ctx) => PokelolEngine.OrderItems(run, Required(p.Uid, "Champion"), Required(p.To, "Build"), p.Items ?? throw new PokelolEngineException("Ordre manquant.")),
                "swap" => (run, ctx) => PokelolEngine.SwapChampions(run, Required(p.Out, "Champion sortant"), Required(p.In, "Champion entrant"), ctx.Now),
                "extra-item" => (run, ctx) => PokelolEngine.SetExtraItem(run, Required(p.Uid, "Champion"), p.Slot ?? -1, p.ItemId ?? 0, ctx.Catalog, ctx.Now),
                "keystone" => (run, ctx) => PokelolEngine.ChangeKeystone(run, Required(p.Uid, "Champion"), p.Keystone ?? 0, p.Page, ctx.Catalog, ctx.Now),
                "extra-keystone" => (run, ctx) => PokelolEngine.SetExtraKeystone(run, Required(p.Uid, "Champion"), p.Keystone ?? 0, p.Page, ctx.Catalog, ctx.Now),
                "build-perk" => (run, ctx) => PokelolEngine.UseBuildPerk(run, Required(p.Uid, "Champion"), Required(p.Perk, "Avantage"), ctx.Now),
                "evolve" => (run, ctx) => PokelolEngine.Evolve(run, Required(p.Uid, "Champion"), p.Skin ?? 0, ctx),
                "skin" => (run, ctx) => PokelolEngine.WearSkin(run, Required(p.Uid, "Champion"), p.Skin ?? 0, ctx.Catalog),
                "buy" => (run, ctx) =>
                {
                    ctx.Traits = traits;
                    return PokelolEngine.BuyItem(run, Required(p.Item, "Objet"), p.Parents, ctx);
                },
                "daycare" => (run, ctx) =>
                {
                    ctx.Traits = traits;
                    return PokelolEngine.LeaveAtDaycare(run, p.Parents ?? new List<string>(), ctx);
                },
                "loot-open" => (run, ctx) => PokelolEngine.OpenLoot(run, Required(p.LootId, "Coffre"), ctx),
                "use" => (run, ctx) => PokelolEngine.UseItem(run, Required(p.Item, "Objet"), p.Target, ctx.Now),
                _ => throw new PokelolEngineException($"Action inconnue : {request.Action}.", 404, PokelolErrorCodes.UnknownAction),
            };

            return await this.runs.Act(request.RunId, player.Id, keepUndo, action, cancellationToken);
        }

        private static string Required(string? value, string what)
            => string.IsNullOrWhiteSpace(value) ? throw new PokelolEngineException($"{what} manquant.") : value;
    }
}
