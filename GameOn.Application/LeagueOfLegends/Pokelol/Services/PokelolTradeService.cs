// <copyright file="PokelolTradeService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// Trades between two players' runs. The rules are the engine's (<see cref="PokelolEngine.TradeProblem"/>,
    /// <see cref="PokelolEngine.ApplyTrade"/>); this keeps the offers and moves both runs at once, under both locks.
    /// </summary>
    public class PokelolTradeService : IPokelolTradeService
    {
        private readonly IApplicationDbContext context;
        private readonly IPokelolRunService runs;
        private readonly IPokelolRunLock runLock;

        /// <summary>
        /// Initializes a new instance of the <see cref="PokelolTradeService"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="runs">Run service, for the players' skins and the run returned.</param>
        /// <param name="runLock">Run locks.</param>
        public PokelolTradeService(IApplicationDbContext context, IPokelolRunService runs, IPokelolRunLock runLock)
        {
            this.context = context;
            this.runs = runs;
            this.runLock = runLock;
        }

        /// <inheritdoc/>
        public async Task<List<PokelolTradePartnerDto>> Partners(int runId, int playerId, CancellationToken cancellationToken)
        {
            var mine = await this.LoadOwned(runId, playerId, tracked: false, cancellationToken);
            var person = Person(mine.Player);
            var candidates = await this.context.PokelolRuns
                .AsNoTracking()
                .Include(r => r.Player)
                .Where(r => r.Id != runId && r.Mode == mine.Mode && r.Player.PokelolAccess && (r.Status == "active" || r.Status == "paused"))
                .OrderBy(r => r.Player.Nickname)
                .ToListAsync(cancellationToken);

            return candidates
                .Where(r => Person(r.Player) != person)
                .Select(r =>
                {
                    var run = PokelolRunService.Read(r);
                    return new PokelolTradePartnerDto
                    {
                        RunId = r.Id,
                        Number = r.Number,
                        Player = PokelolRunViews.PlayerRef(r.Player),
                        Gold = run.Gold,
                        TradeWait = PokelolEngine.TradeWait(run),
                        Champions = PokelolEngine.TeamChamps(run).Concat(PokelolEngine.PcChamps(run))
                            .Where(c => c.Status == "alive")
                            .Select(c => PokelolTradeViews.Champion(run, c))
                            .ToList(),
                    };
                })
                .ToList();
        }

        /// <inheritdoc/>
        public async Task<PokelolActionResultDto> Offer(int runId, int playerId, PokelolTradeOfferRequest request, CancellationToken cancellationToken)
        {
            var from = await this.LoadOwned(runId, playerId, tracked: false, cancellationToken);
            var to = await this.context.PokelolRuns.AsNoTracking().Include(r => r.Player).FirstOrDefaultAsync(r => r.Id == request.ToRunId, cancellationToken)
                ?? throw new PokelolEngineException("Run introuvable.", 404, PokelolErrorCodes.RunNotFound);
            if (Person(from.Player) == Person(to.Player))
            {
                throw new PokelolEngineException("On n’échange qu’avec un autre joueur.");
            }

            RequireAccess(to.Player);
            var problem = PokelolEngine.TradeProblem(PokelolRunService.Read(from), from.Player.Nickname, request.Give, request.GiveGold, PokelolRunService.Read(to), to.Player.Nickname, request.Want, request.WantGold);
            if (problem is not null)
            {
                throw new PokelolEngineException(problem);
            }

            var open = await this.context.PokelolTrades.AnyAsync(
                t => t.Status == "pending" && ((t.FromRunId == from.Id && t.ToRunId == to.Id) || (t.FromRunId == to.Id && t.ToRunId == from.Id)),
                cancellationToken);
            if (open)
            {
                throw new PokelolEngineException($"Une offre attend déjà une réponse entre {from.Player.Nickname} et {to.Player.Nickname} : annule-la ou réponds-y d’abord.", 409, PokelolErrorCodes.Conflict);
            }

            this.context.PokelolTrades.Add(new PokelolTrade
            {
                FromRunId = from.Id,
                ToRunId = to.Id,
                FromUid = request.Give,
                ToUid = request.Want,
                FromGold = request.GiveGold,
                ToGold = request.WantGold,
                CreatedOn = DateTime.UtcNow,
            });
            await this.context.SaveChangesAsync(cancellationToken);

            var toast = new PokelolToast { Kind = "info", Title = "Offre envoyée", Text = $"{to.Player.Nickname} peut l’accepter depuis sa run." };
            return new PokelolActionResultDto { Run = await this.runs.View(from.Id, playerId, cancellationToken), Toasts = new List<PokelolToast> { toast } };
        }

        /// <inheritdoc/>
        public async Task<PokelolActionResultDto> Answer(int tradeId, int playerId, string answer, CancellationToken cancellationToken)
        {
            if (answer is not "accept" and not "refuse" and not "cancel")
            {
                throw new PokelolEngineException("Réponse inconnue : accepter, refuser ou annuler.", 400, PokelolErrorCodes.UnknownAction);
            }

            var trade = await this.context.PokelolTrades.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tradeId, cancellationToken)
                ?? throw new PokelolEngineException("Offre introuvable.", 404, PokelolErrorCodes.NotFound);
            var mine = answer == "cancel" ? trade.FromRunId : trade.ToRunId;

            await this.runs.WarmUp(cancellationToken);

            // Both runs move together: their locks are taken in one order, so two trades never wait on each other.
            using (await this.runLock.Acquire(Math.Min(trade.FromRunId, trade.ToRunId), cancellationToken))
            using (await this.runLock.Acquire(Math.Max(trade.FromRunId, trade.ToRunId), cancellationToken))
            {
                var entity = await this.context.PokelolTrades.FirstAsync(t => t.Id == tradeId, cancellationToken);
                var acting = await this.LoadOwned(mine, playerId, tracked: true, cancellationToken);
                if (entity.Status != "pending")
                {
                    throw new PokelolEngineException("Cette offre n’attend plus de réponse.", 409, PokelolErrorCodes.Conflict);
                }

                var toasts = new List<PokelolToast>();
                if (answer == "accept")
                {
                    toasts = await this.Accept(entity, acting, cancellationToken);
                }

                entity.Status = answer switch { "accept" => "accepted", "refuse" => "refused", _ => "cancelled" };
                entity.ResolvedOn = DateTime.UtcNow;
                await this.context.SaveChangesAsync(cancellationToken);
                return new PokelolActionResultDto { Run = await this.runs.View(mine, playerId, cancellationToken), Toasts = toasts };
            }
        }

        // The caller has access, or the request would not have come this far: the other player may have lost theirs.
        private static void RequireAccess(Player other)
        {
            if (!other.PokelolAccess)
            {
                throw new PokelolEngineException($"{other.Nickname} n’a plus accès à PokeLoL : pas d’échange possible.", 409, PokelolErrorCodes.Conflict);
            }
        }

        // One person behind a main account and its smurfs.
        private static int Person(Player player) => player.PrimaryPlayerId ?? player.Id;

        // Moves both runs; the offers that gave or asked either champion are void after it.
        private async Task<List<PokelolToast>> Accept(PokelolTrade trade, PokelolRun to, CancellationToken cancellationToken)
        {
            var from = await this.context.PokelolRuns.Include(r => r.Player).FirstOrDefaultAsync(r => r.Id == trade.FromRunId, cancellationToken)
                ?? throw new PokelolEngineException("La run qui proposait l’échange n’existe plus.", 409, PokelolErrorCodes.Conflict);
            if (Person(from.Player) == Person(to.Player))
            {
                throw new PokelolEngineException("On n’échange qu’avec un autre joueur.");
            }

            RequireAccess(from.Player);
            var fromRun = PokelolRunService.Read(from);
            var toRun = PokelolRunService.Read(to);
            var fromCtx = await this.runs.CreateContext(from.PlayerId, fromRun.Account?.Puuid, cancellationToken);
            var toCtx = await this.runs.CreateContext(to.PlayerId, toRun.Account?.Puuid, cancellationToken);
            var problem = PokelolEngine.TradeProblem(fromRun, from.Player.Nickname, trade.FromUid, trade.FromGold, toRun, to.Player.Nickname, trade.ToUid, trade.ToGold);
            if (problem is not null)
            {
                throw new PokelolEngineException(problem, 409, PokelolErrorCodes.Conflict);
            }

            var (_, accepted) = PokelolEngine.ApplyTrade(fromRun, from.Player.Nickname, trade.FromUid, trade.FromGold, fromCtx.OwnedSkins, toRun, to.Player.Nickname, trade.ToUid, trade.ToGold, toCtx.OwnedSkins, toCtx.Now);

            // Undoing a game from before the trade would bring a champion back to both runs.
            from.UndoState = null;
            to.UndoState = null;
            PokelolRunViews.WriteColumns(from, fromRun, toCtx.Now);
            PokelolRunViews.WriteColumns(to, toRun, toCtx.Now);

            var stale = await this.context.PokelolTrades
                .Where(t => t.Id != trade.Id && t.Status == "pending"
                    && ((t.FromRunId == from.Id && t.FromUid == trade.FromUid) || (t.ToRunId == from.Id && t.ToUid == trade.FromUid)
                        || (t.FromRunId == to.Id && t.FromUid == trade.ToUid) || (t.ToRunId == to.Id && t.ToUid == trade.ToUid)))
                .ToListAsync(cancellationToken);
            foreach (var t in stale)
            {
                t.Status = "cancelled";
                t.ResolvedOn = toCtx.Now;
            }

            return accepted.Toasts;
        }

        private async Task<PokelolRun> LoadOwned(int runId, int playerId, bool tracked, CancellationToken cancellationToken)
        {
            var query = this.context.PokelolRuns.Include(r => r.Player).AsQueryable();
            var entity = await (tracked ? query : query.AsNoTracking()).FirstOrDefaultAsync(r => r.Id == runId, cancellationToken)
                ?? throw new PokelolEngineException("Run introuvable.", 404, PokelolErrorCodes.RunNotFound);
            if (entity.PlayerId != playerId)
            {
                throw new PokelolEngineException("Cette run n’est pas la tienne : tu peux la regarder, pas la jouer.", 403, PokelolErrorCodes.NotOwner);
            }

            return entity;
        }
    }
}
