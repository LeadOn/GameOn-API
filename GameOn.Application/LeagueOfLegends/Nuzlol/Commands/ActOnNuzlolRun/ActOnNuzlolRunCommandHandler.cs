// <copyright file="ActOnNuzlolRunCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.ActOnNuzlolRun
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// ActOnNuzlolRunCommandHandler class.
    /// </summary>
    public class ActOnNuzlolRunCommandHandler : IRequestHandler<ActOnNuzlolRunCommand, NuzlolActionResultDto>
    {
        private readonly INuzlolRunService runs;
        private readonly INuzlolTraitProvider traits;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="ActOnNuzlolRunCommandHandler"/> class.
        /// </summary>
        /// <param name="runs">Run service.</param>
        /// <param name="traits">Champion positions and regions, for eggs.</param>
        /// <param name="mediator">Mediator.</param>
        public ActOnNuzlolRunCommandHandler(INuzlolRunService runs, INuzlolTraitProvider traits, ISender mediator)
        {
            this.runs = runs;
            this.traits = traits;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<NuzlolActionResultDto> Handle(ActOnNuzlolRunCommand request, CancellationToken cancellationToken)
        {
            var player = await NuzlolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            var p = request.Request;

            if (request.Action == "rules" && !request.IsAdmin)
            {
                throw new NuzlolEngineException("Seuls les admins peuvent modifier les règles d’une run.", 403);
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
            var traits = request.Action == "buy" && p.Item is not null && p.Item.StartsWith("egg_", StringComparison.Ordinal)
                ? await this.traits.Get(cancellationToken)
                : null;

            Func<NuzlolRunState, NuzlolContext, NuzlolOutcome> action = request.Action switch
            {
                "starter" => (run, ctx) => NuzlolEngine.ChooseStarter(run, p.Index ?? -1, p.Nickname, ctx.Now),
                "pause" => (run, ctx) => NuzlolEngine.PauseRun(run, ctx.Now),
                "resume" => (run, ctx) => NuzlolEngine.ResumeRun(run, ctx.Now),
                "abandon" => (run, ctx) => NuzlolEngine.AbandonRun(run, ctx.Now),
                "park" => (run, ctx) => NuzlolEngine.ParkRun(run, ctx.Now),
                "activate" => (run, ctx) => NuzlolEngine.ActivateRun(run, ctx.Now),
                "rules" => (run, ctx) => NuzlolEngine.UpdateRules(run, p.Rules ?? throw new NuzlolEngineException("Règles manquantes."), ctx.Now),
                "wheel-spin" => (run, ctx) =>
                {
                    NuzlolEngine.SpinWheel(run, Required(p.WheelId, "Roue"), ctx, p.Reroll);
                    return new NuzlolOutcome();
                },
                "wheel-confirm" => (run, ctx) => NuzlolEngine.ConfirmWheel(run, Required(p.WheelId, "Roue"), p.Nickname, ctx.Now),
                "rename" => (run, ctx) => NuzlolEngine.RenameChampion(run, Required(p.Uid, "Champion"), p.Nickname),
                "move" => (run, ctx) => NuzlolEngine.MoveChampion(run, Required(p.Uid, "Champion"), Required(p.To, "Destination"), ctx.Now),
                "order" => (run, ctx) => NuzlolEngine.OrderChampions(run, Required(p.To, "Liste"), p.Order ?? throw new NuzlolEngineException("Ordre manquant.")),
                "swap" => (run, ctx) => NuzlolEngine.SwapChampions(run, Required(p.Out, "Champion sortant"), Required(p.In, "Champion entrant"), ctx.Now),
                "extra-item" => (run, ctx) => NuzlolEngine.SetExtraItem(run, Required(p.Uid, "Champion"), p.Slot ?? -1, p.ItemId ?? 0, ctx.Catalog, ctx.Now),
                "keystone" => (run, ctx) => NuzlolEngine.ChangeKeystone(run, Required(p.Uid, "Champion"), p.Keystone ?? 0, p.Page, ctx.Catalog, ctx.Now),
                "extra-keystone" => (run, ctx) => NuzlolEngine.SetExtraKeystone(run, Required(p.Uid, "Champion"), p.Keystone ?? 0, p.Page, ctx.Catalog, ctx.Now),
                "build-perk" => (run, ctx) => NuzlolEngine.UseBuildPerk(run, Required(p.Uid, "Champion"), Required(p.Perk, "Avantage"), ctx.Now),
                "evolve" => (run, ctx) => NuzlolEngine.Evolve(run, Required(p.Uid, "Champion"), p.Skin ?? 0, ctx),
                "skin" => (run, ctx) => NuzlolEngine.WearSkin(run, Required(p.Uid, "Champion"), p.Skin ?? 0),
                "buy" => (run, ctx) =>
                {
                    ctx.Traits = traits;
                    return NuzlolEngine.BuyItem(run, Required(p.Item, "Objet"), p.Parents, ctx);
                },
                "loot-open" => (run, ctx) => NuzlolEngine.OpenLoot(run, Required(p.LootId, "Coffre"), ctx),
                "use" => (run, ctx) => NuzlolEngine.UseItem(run, Required(p.Item, "Objet"), p.Target, ctx.Now),
                _ => throw new NuzlolEngineException($"Action inconnue : {request.Action}.", 404, NuzlolErrorCodes.UnknownAction),
            };

            return await this.runs.Act(request.RunId, player.Id, keepUndo, action, cancellationToken);
        }

        private static string Required(string? value, string what)
            => string.IsNullOrWhiteSpace(value) ? throw new NuzlolEngineException($"{what} manquant.") : value;
    }
}
