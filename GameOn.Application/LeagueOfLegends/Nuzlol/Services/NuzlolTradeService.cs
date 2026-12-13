// <copyright file="NuzlolTradeService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Services
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// Trades between two players' runs. The rules are the engine's (<see cref="NuzlolEngine.TradeProblem"/>,
    /// <see cref="NuzlolEngine.ApplyTrade"/>); this keeps the offers and moves both runs at once, under both locks.
    /// </summary>
    public class NuzlolTradeService : INuzlolTradeService
    {
        private readonly IApplicationDbContext context;
        private readonly INuzlolRunService runs;
        private readonly INuzlolRunLock runLock;

        /// <summary>
        /// Initializes a new instance of the <see cref="NuzlolTradeService"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="runs">Run service, for the players' skins and the run returned.</param>
        /// <param name="runLock">Run locks.</param>
        public NuzlolTradeService(IApplicationDbContext context, INuzlolRunService runs, INuzlolRunLock runLock)
        {
            this.context = context;
            this.runs = runs;
            this.runLock = runLock;
        }

        /// <inheritdoc/>
        public async Task<List<NuzlolTradePartnerDto>> Partners(int runId, int playerId, CancellationToken cancellationToken)
        {
            var mine = await this.LoadOwned(runId, playerId, tracked: false, cancellationToken);
            var person = Person(mine.Player);
            var candidates = await this.context.NuzlolRuns
                .AsNoTracking()
                .Include(r => r.Player)
                .Where(r => r.Id != runId && r.Mode == mine.Mode && (r.Status == "active" || r.Status == "paused"))
                .OrderBy(r => r.Player.Nickname)
                .ToListAsync(cancellationToken);

            return candidates
                .Where(r => Person(r.Player) != person)
                .Select(r =>
                {
                    var run = NuzlolRunService.Read(r);
                    return new NuzlolTradePartnerDto
                    {
                        RunId = r.Id,
                        Number = r.Number,
                        Player = NuzlolRunViews.PlayerRef(r.Player),
                        Gold = run.Gold,
                        TradeWait = NuzlolEngine.TradeWait(run),
                        Champions = NuzlolEngine.TeamChamps(run).Concat(NuzlolEngine.PcChamps(run))
                            .Where(c => c.Status == "alive")
                            .Select(c => NuzlolTradeViews.Champion(run, c))
                            .ToList(),
                    };
                })
                .ToList();
        }

        /// <inheritdoc/>
        public async Task<NuzlolActionResultDto> Offer(int runId, int playerId, NuzlolTradeOfferRequest request, CancellationToken cancellationToken)
        {
            var from = await this.LoadOwned(runId, playerId, tracked: false, cancellationToken);
            var to = await this.context.NuzlolRuns.AsNoTracking().Include(r => r.Player).FirstOrDefaultAsync(r => r.Id == request.ToRunId, cancellationToken)
                ?? throw new NuzlolEngineException("Run introuvable.", 404, NuzlolErrorCodes.RunNotFound);
            if (Person(from.Player) == Person(to.Player))
            {
                throw new NuzlolEngineException("On n’échange qu’avec un autre joueur.");
            }

            var problem = NuzlolEngine.TradeProblem(NuzlolRunService.Read(from), from.Player.Nickname, request.Give, request.GiveGold, NuzlolRunService.Read(to), to.Player.Nickname, request.Want, request.WantGold);
            if (problem is not null)
            {
                throw new NuzlolEngineException(problem);
            }

            var open = await this.context.NuzlolTrades.AnyAsync(
                t => t.Status == "pending" && ((t.FromRunId == from.Id && t.ToRunId == to.Id) || (t.FromRunId == to.Id && t.ToRunId == from.Id)),
                cancellationToken);
            if (open)
            {
                throw new NuzlolEngineException($"Une offre attend déjà une réponse entre {from.Player.Nickname} et {to.Player.Nickname} : annule-la ou réponds-y d’abord.", 409, NuzlolErrorCodes.Conflict);
            }

            this.context.NuzlolTrades.Add(new NuzlolTrade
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

            var toast = new NuzlolToast { Kind = "info", Title = "Offre envoyée", Text = $"{to.Player.Nickname} peut l’accepter depuis sa run." };
            return new NuzlolActionResultDto { Run = await this.runs.View(from.Id, playerId, cancellationToken), Toasts = new List<NuzlolToast> { toast } };
        }

        /// <inheritdoc/>
        public async Task<NuzlolActionResultDto> Answer(int tradeId, int playerId, string answer, CancellationToken cancellationToken)
        {
            if (answer is not "accept" and not "refuse" and not "cancel")
            {
                throw new NuzlolEngineException("Réponse inconnue : accepter, refuser ou annuler.", 400, NuzlolErrorCodes.UnknownAction);
            }

            var trade = await this.context.NuzlolTrades.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tradeId, cancellationToken)
                ?? throw new NuzlolEngineException("Offre introuvable.", 404, NuzlolErrorCodes.NotFound);
            var mine = answer == "cancel" ? trade.FromRunId : trade.ToRunId;

            // Both runs move together: their locks are taken in one order, so two trades never wait on each other.
            using (await this.runLock.Acquire(Math.Min(trade.FromRunId, trade.ToRunId), cancellationToken))
            using (await this.runLock.Acquire(Math.Max(trade.FromRunId, trade.ToRunId), cancellationToken))
            {
                var entity = await this.context.NuzlolTrades.FirstAsync(t => t.Id == tradeId, cancellationToken);
                var acting = await this.LoadOwned(mine, playerId, tracked: true, cancellationToken);
                if (entity.Status != "pending")
                {
                    throw new NuzlolEngineException("Cette offre n’attend plus de réponse.", 409, NuzlolErrorCodes.Conflict);
                }

                var toasts = new List<NuzlolToast>();
                if (answer == "accept")
                {
                    toasts = await this.Accept(entity, acting, cancellationToken);
                }

                entity.Status = answer switch { "accept" => "accepted", "refuse" => "refused", _ => "cancelled" };
                entity.ResolvedOn = DateTime.UtcNow;
                await this.context.SaveChangesAsync(cancellationToken);
                return new NuzlolActionResultDto { Run = await this.runs.View(mine, playerId, cancellationToken), Toasts = toasts };
            }
        }

        // One person behind a main account and its smurfs.
        private static int Person(Player player) => player.PrimaryPlayerId ?? player.Id;

        // Moves both runs; the offers that gave or asked either champion are void after it.
        private async Task<List<NuzlolToast>> Accept(NuzlolTrade trade, NuzlolRun to, CancellationToken cancellationToken)
        {
            var from = await this.context.NuzlolRuns.Include(r => r.Player).FirstOrDefaultAsync(r => r.Id == trade.FromRunId, cancellationToken)
                ?? throw new NuzlolEngineException("La run qui proposait l’échange n’existe plus.", 409, NuzlolErrorCodes.Conflict);
            if (Person(from.Player) == Person(to.Player))
            {
                throw new NuzlolEngineException("On n’échange qu’avec un autre joueur.");
            }

            var fromRun = NuzlolRunService.Read(from);
            var toRun = NuzlolRunService.Read(to);
            var fromCtx = await this.runs.CreateContext(from.PlayerId, fromRun.Account?.Puuid, cancellationToken);
            var toCtx = await this.runs.CreateContext(to.PlayerId, toRun.Account?.Puuid, cancellationToken);
            var problem = NuzlolEngine.TradeProblem(fromRun, from.Player.Nickname, trade.FromUid, trade.FromGold, toRun, to.Player.Nickname, trade.ToUid, trade.ToGold);
            if (problem is not null)
            {
                throw new NuzlolEngineException(problem, 409, NuzlolErrorCodes.Conflict);
            }

            var (_, accepted) = NuzlolEngine.ApplyTrade(fromRun, from.Player.Nickname, trade.FromUid, trade.FromGold, fromCtx.OwnedSkins, toRun, to.Player.Nickname, trade.ToUid, trade.ToGold, toCtx.OwnedSkins, toCtx.Now);

            // Undoing a game from before the trade would bring a champion back to both runs.
            from.UndoState = null;
            to.UndoState = null;
            NuzlolRunViews.WriteColumns(from, fromRun, toCtx.Now);
            NuzlolRunViews.WriteColumns(to, toRun, toCtx.Now);

            var stale = await this.context.NuzlolTrades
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

        private async Task<NuzlolRun> LoadOwned(int runId, int playerId, bool tracked, CancellationToken cancellationToken)
        {
            var query = this.context.NuzlolRuns.Include(r => r.Player).AsQueryable();
            var entity = await (tracked ? query : query.AsNoTracking()).FirstOrDefaultAsync(r => r.Id == runId, cancellationToken)
                ?? throw new NuzlolEngineException("Run introuvable.", 404, NuzlolErrorCodes.RunNotFound);
            if (entity.PlayerId != playerId)
            {
                throw new NuzlolEngineException("Cette run n’est pas la tienne : tu peux la regarder, pas la jouer.", 403, NuzlolErrorCodes.NotOwner);
            }

            return entity;
        }
    }
}
