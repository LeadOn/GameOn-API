// <copyright file="PokelolRunService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Summoners.Commands.UpdatePlayerSummoner;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using GameOn.External.DataDragon.Interfaces;
    using GameOn.External.DataDragon.Models;
    using MediatR;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Reads, changes and synchronises PokeLoL runs.
    /// </summary>
    public class PokelolRunService : IPokelolRunService
    {
        /// <summary>
        /// How long a ranked game's LP are awaited before they are settled without them; the game itself counts as soon
        /// as it is imported. League-v4 moves a few minutes after the game, and the per-game LP is only attributed on the
        /// refresh after that.
        /// </summary>
        public static readonly TimeSpan LpWait = TimeSpan.FromMinutes(20);

        /// <summary>
        /// A refresh asked by the run is skipped when the account was refreshed this recently.
        /// </summary>
        public static readonly TimeSpan RefreshCooldown = TimeSpan.FromSeconds(90);

        // A game imported while its timeline or one of its participants is still missing waits this long for the
        // rest before being applied as it is.
        private static readonly TimeSpan IncompleteWait = TimeSpan.FromMinutes(45);

        private readonly IApplicationDbContext context;
        private readonly IDataDragonService dataDragon;
        private readonly IPokelolBaseKitProvider baseKits;
        private readonly IPokelolSkinValueProvider skinValues;
        private readonly IPokelolTraitProvider traits;
        private readonly IPokelolRunLock runLock;
        private readonly IServiceScopeFactory scopes;
        private readonly ILogger<PokelolRunService> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="PokelolRunService"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="dataDragon">Data Dragon client.</param>
        /// <param name="baseKits">Base builds.</param>
        /// <param name="skinValues">What the skins are worth.</param>
        /// <param name="traits">Champion positions and regions.</param>
        /// <param name="runLock">Run locks.</param>
        /// <param name="scopes">Scope factory, for the Riot refresh.</param>
        /// <param name="logger">Logger.</param>
        public PokelolRunService(IApplicationDbContext context, IDataDragonService dataDragon, IPokelolBaseKitProvider baseKits, IPokelolSkinValueProvider skinValues, IPokelolTraitProvider traits, IPokelolRunLock runLock, IServiceScopeFactory scopes, ILogger<PokelolRunService> logger)
        {
            this.context = context;
            this.dataDragon = dataDragon;
            this.baseKits = baseKits;
            this.skinValues = skinValues;
            this.traits = traits;
            this.runLock = runLock;
            this.scopes = scopes;
            this.logger = logger;
        }

        /// <summary>
        /// Reads a run's document, with its ID and player from the row.
        /// </summary>
        /// <param name="entity">The run.</param>
        /// <returns>Its document.</returns>
        public static PokelolRunState Read(PokelolRun entity)
        {
            var run = PokelolJson.ReadRun(entity.State);
            run.Id = entity.Id;
            run.PlayerId = entity.PlayerId;
            return run;
        }

        /// <inheritdoc/>
        public async Task WarmUp(CancellationToken cancellationToken)
        {
            await this.skinValues.Get(await this.dataDragon.GetCatalog(cancellationToken), cancellationToken);
            await this.traits.Get(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<PokelolContext> CreateContext(int playerId, string? puuid, CancellationToken cancellationToken)
        {
            var catalog = await this.dataDragon.GetCatalog(cancellationToken);

            // The run's account's skins: its own profile when it is a smurf, the player's when it is the main.
            // Skins read while the client was signed in on another account are never this run's.
            var profile = puuid is null
                ? await this.context.PokelolProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.PlayerId == playerId, cancellationToken)
                : await this.context.PokelolProfiles
                    .AsNoTracking()
                    .Where(x => x.OwnedSkinsPuuid == puuid && (x.PlayerId == playerId || x.Player.PrimaryPlayerId == playerId))
                    .OrderByDescending(x => x.OwnedSkinsUpdatedOn)
                    .FirstOrDefaultAsync(cancellationToken);
            var owned = PokelolJson.ReadOrDefault<Dictionary<string, List<int>>>(profile?.OwnedSkins);
            var champions = PokelolJson.ReadOrDefault<List<string>>(profile?.OwnedChampions);

            return new PokelolContext
            {
                Catalog = catalog,
                OwnedSkins = owned,
                OwnedChampions = champions?.ToHashSet(),
                SkinValues = await this.skinValues.Get(catalog, cancellationToken),
                Traits = await this.traits.Get(cancellationToken),
                Rng = new Random(),
                Now = DateTime.UtcNow,
            };
        }

        /// <inheritdoc/>
        public async Task<PokelolRank?> CurrentRank(int playerId, string mode, CancellationToken cancellationToken)
        {
            var queueType = PokelolRuleBook.RankedQueueType(mode);
            if (queueType is null)
            {
                return null;
            }

            var snapshot = await this.LatestSnapshot(playerId, queueType, cancellationToken);
            return snapshot is null ? null : PokelolLpSettlement.ToRank(snapshot);
        }

        /// <inheritdoc/>
        public async Task<PokelolActionResultDto> Act(int runId, int playerId, bool keepUndo, Func<PokelolRunState, PokelolContext, PokelolOutcome> action, CancellationToken cancellationToken)
        {
            await this.WarmUp(cancellationToken);
            using (await this.runLock.Acquire(runId, cancellationToken))
            {
                var entity = await this.LoadOwned(runId, playerId, cancellationToken);
                var run = Read(entity);
                var ctx = await this.CreateContext(entity.PlayerId, run.Account?.Puuid, cancellationToken);

                var outcome = action(run, ctx);
                PokelolEngine.LearnRegions(run, ctx.Traits);
                await this.baseKits.Fill(run, ctx, cancellationToken);

                if (!keepUndo)
                {
                    entity.UndoState = null;
                }

                PokelolRunViews.WriteColumns(entity, run, ctx.Now);
                await this.context.SaveChangesAsync(cancellationToken);

                return new PokelolActionResultDto { Run = await this.Complete(PokelolRunViews.Dto(entity, run, entity.Player, playerId, ctx.Now, ctx), entity.Player, cancellationToken), Toasts = outcome.Toasts };
            }
        }

        /// <inheritdoc/>
        public async Task<PokelolActionResultDto> Undo(int runId, int playerId, CancellationToken cancellationToken)
        {
            using (await this.runLock.Acquire(runId, cancellationToken))
            {
                var entity = await this.LoadOwned(runId, playerId, cancellationToken);
                if (entity.UndoState is null)
                {
                    throw new PokelolEngineException("Rien à annuler : seule la dernière game peut l’être, juste après avoir été comptée.", 409, PokelolErrorCodes.NothingToUndo);
                }

                var current = Read(entity);
                var restored = PokelolJson.ReadRun(entity.UndoState);
                restored.Id = entity.Id;
                var now = DateTime.UtcNow;
                var outcome = PokelolEngine.AfterUndo(restored, current.Games.LastOrDefault()?.GameId, now);
                PokelolEngine.KeepFlowers(restored, current);

                entity.UndoState = null;
                PokelolRunViews.WriteColumns(entity, restored, now);
                await this.context.SaveChangesAsync(cancellationToken);

                return new PokelolActionResultDto { Run = await this.Complete(PokelolRunViews.Dto(entity, restored, entity.Player, playerId, now), entity.Player, cancellationToken), Toasts = outcome.Toasts };
            }
        }

        /// <inheritdoc/>
        public async Task<PokelolRunDto> LeaveFlower(int runId, string uid, Player visitor, CancellationToken cancellationToken)
        {
            using (await this.runLock.Acquire(runId, cancellationToken))
            {
                var entity = await this.Load(runId, cancellationToken);
                if (!entity.Player.PokelolAccess)
                {
                    throw new PokelolEngineException($"{entity.Player.Nickname} n’a plus accès à PokeLoL : ses tombes ne reçoivent plus de fleurs.", 409, PokelolErrorCodes.Conflict);
                }

                var run = Read(entity);
                PokelolEngine.LeaveFlower(run, uid, visitor.Id, visitor.Nickname, DateTime.UtcNow);
                entity.State = PokelolJson.Write(run);
                await this.context.SaveChangesAsync(cancellationToken);
            }

            return await this.View(runId, visitor.Id, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<PokelolActionResultDto> Sync(int runId, int? viewerId, bool refresh, CancellationToken cancellationToken)
        {
            var (entity, run, ctx, toasts, now) = await this.SyncCore(runId, refresh, cancellationToken);
            return new PokelolActionResultDto { Run = await this.Complete(PokelolRunViews.Dto(entity, run, entity.Player, viewerId, now, ctx), entity.Player, cancellationToken), Toasts = toasts };
        }

        /// <inheritdoc/>
        public async Task SyncInBackground(int runId, bool refresh, CancellationToken cancellationToken)
            => await this.SyncCore(runId, refresh, cancellationToken);

        /// <inheritdoc/>
        public async Task<bool> DrawPendingSkins(int runId, string puuid, CancellationToken cancellationToken)
        {
            await this.WarmUp(cancellationToken);
            using (await this.runLock.Acquire(runId, cancellationToken))
            {
                var entity = await this.context.PokelolRuns.FirstOrDefaultAsync(x => x.Id == runId, cancellationToken);
                if (entity is null)
                {
                    return false;
                }

                var run = Read(entity);
                if (run.Account?.Puuid != puuid)
                {
                    return false;
                }

                var ctx = await this.CreateContext(entity.PlayerId, puuid, cancellationToken);

                // Still unknown for this account (no list read for it): the pending skins keep waiting.
                if (ctx.OwnedSkins is null || PokelolEngine.ApplyOwnedSkins(run, ctx) == 0)
                {
                    return false;
                }

                // The undo point is kept: it only brings back the game before, the skins are drawn again after it.
                PokelolRunViews.WriteColumns(entity, run, ctx.Now);
                await this.context.SaveChangesAsync(cancellationToken);
                return true;
            }
        }

        /// <inheritdoc/>
        public async Task<PokelolRunDto> View(int runId, int? viewerId, CancellationToken cancellationToken)
        {
            var entity = await this.context.PokelolRuns
                .AsNoTracking()
                .Include(x => x.Player)
                .FirstOrDefaultAsync(x => x.Id == runId, cancellationToken)
                ?? throw new PokelolEngineException("Run introuvable.", 404, PokelolErrorCodes.RunNotFound);

            var run = Read(entity);
            var ctx = run.Status is "starter" or "active" or "paused" ? await this.CreateContext(entity.PlayerId, run.Account?.Puuid, cancellationToken) : null;
            return await this.Complete(PokelolRunViews.Dto(entity, run, entity.Player, viewerId, DateTime.UtcNow, ctx), entity.Player, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task RememberLiveSkins(int runId, PokelolLiveSkins seen, CancellationToken cancellationToken)
        {
            using (await this.runLock.Acquire(runId, cancellationToken))
            {
                var entity = await this.context.PokelolRuns.FirstOrDefaultAsync(x => x.Id == runId, cancellationToken);
                if (entity is null)
                {
                    return;
                }

                var run = Read(entity);
                if (PokelolJson.Write(run.LiveSkins) == PokelolJson.Write(seen))
                {
                    return;
                }

                // Only the document changes: the columns, the undo point and the sync time stay as they are.
                run.LiveSkins = seen;
                entity.State = PokelolJson.Write(run);
                await this.context.SaveChangesAsync(cancellationToken);
            }
        }

        /// <inheritdoc/>
        public async Task ParkOthers(int runId, int playerId, CancellationToken cancellationToken)
        {
            var head = await this.context.PokelolRuns
                .AsNoTracking()
                .Where(x => x.Id == runId && x.PlayerId == playerId)
                .Select(x => new { x.Mode, x.Status })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new PokelolEngineException("Run introuvable.", 404, PokelolErrorCodes.RunNotFound);
            if (head.Status != "parked")
            {
                throw new PokelolEngineException("Cette run n’est pas mise de côté.");
            }

            var others = await this.context.PokelolRuns
                .AsNoTracking()
                .Where(x => x.PlayerId == playerId && x.Id != runId && x.Mode == head.Mode && (x.Status == "starter" || x.Status == "active" || x.Status == "paused"))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
            foreach (var id in others)
            {
                await this.Act(id, playerId, false, (run, ctx) => PokelolEngine.ParkRun(run, ctx.Now), cancellationToken);
            }
        }

        /// <inheritdoc/>
        public async Task<PokelolLiveItemWarning?> CheckLiveItems(int runId, string championKey, string gameId, int gameTime, List<int> items, DataDragonCatalog catalog, CancellationToken cancellationToken)
        {
            using (await this.runLock.Acquire(runId, cancellationToken))
            {
                var entity = await this.context.PokelolRuns.FirstOrDefaultAsync(x => x.Id == runId, cancellationToken);
                if (entity is null)
                {
                    return null;
                }

                var run = Read(entity);
                var played = PokelolEngine.TeamChamps(run).FirstOrDefault(c => c.Status == "alive" && c.Key == championKey);
                if (played is null)
                {
                    return null;
                }

                var before = PokelolJson.Write(run.LiveCheck);
                var warning = PokelolEngine.CheckLiveItems(run, played, gameId, gameTime, items, catalog);
                if (PokelolJson.Write(run.LiveCheck) != before)
                {
                    // Only the document changes: the columns, the undo point and the sync time stay as they are.
                    entity.State = PokelolJson.Write(run);
                    await this.context.SaveChangesAsync(cancellationToken);
                }

                return warning;
            }
        }

        private async Task<(PokelolRun Entity, PokelolRunState Run, PokelolContext? Ctx, List<PokelolToast> Toasts, DateTime Now)> SyncCore(int runId, bool refresh, CancellationToken cancellationToken)
        {
            var head = await this.context.PokelolRuns
                .AsNoTracking()
                .Where(x => x.Id == runId)
                .Select(x => new { x.Status, x.PlayerId, x.Player.RiotGamesPUUID, x.Player.LolRefreshedOn })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new PokelolEngineException("Run introuvable.", 404, PokelolErrorCodes.RunNotFound);

            // Riot is asked outside the run's lock: an import takes seconds and the page must stay usable meanwhile.
            if (refresh
                && !string.IsNullOrEmpty(head.RiotGamesPUUID)
                && (head.LolRefreshedOn is null || DateTime.UtcNow - head.LolRefreshedOn > RefreshCooldown)
                && await this.NeedsRiot(runId, head.Status, cancellationToken))
            {
                await this.Refresh(head.PlayerId, cancellationToken);
            }

            await this.WarmUp(cancellationToken);
            using (await this.runLock.Acquire(runId, cancellationToken))
            {
                var entity = await this.Load(runId, cancellationToken);
                var run = Read(entity);
                var toasts = new List<PokelolToast>();
                var now = DateTime.UtcNow;
                PokelolContext? ctx = null;

                if (PokelolEngine.IsLive(run))
                {
                    var player = entity.Player;
                    run.Account ??= new PokelolAccount();
                    if (string.IsNullOrEmpty(run.Account.Puuid) && !string.IsNullOrEmpty(player.RiotGamesPUUID))
                    {
                        run.Account.Puuid = player.RiotGamesPUUID;
                        run.Account.RiotId = PokelolRunViews.PlayerRef(player).RiotId;
                    }

                    ctx = await this.CreateContext(entity.PlayerId, run.Account.Puuid, cancellationToken);
                    PokelolEngine.LearnRegions(run, ctx.Traits);
                    await this.AdoptRank(run, entity.PlayerId, now, cancellationToken);

                    // A build is fixed before any game is judged.
                    this.baseKits.Ensure(run, ctx);
                    var (message, undo) = await this.ApplyNewGames(run, player.PokelolAccessSince, ctx, toasts, cancellationToken);
                    await this.baseKits.Fill(run, ctx, cancellationToken);

                    if (undo is not null)
                    {
                        entity.UndoState = undo;
                    }

                    entity.SyncMessage = message;
                    PokelolRunViews.WriteColumns(entity, run, now);
                }
                else if (run.Games.Any(g => g.LpPending) && !string.IsNullOrEmpty(run.Account?.Puuid))
                {
                    // A run that ended, or was set aside, right after a game still takes that game's LP.
                    await this.SettlePendingLp(run, run.Account.Puuid, toasts, now, cancellationToken);
                    PokelolRunViews.WriteColumns(entity, run, now);
                }

                entity.LastSyncOn = now;
                await this.context.SaveChangesAsync(cancellationToken);

                return (entity, run, ctx, toasts, now);
            }
        }

        /// <summary>
        /// Finds the other crew runs that played this run's recent games: a game shared by two players of PokeLoL shows both runs.
        /// Computed on read, so a mate whose run syncs later still appears; nothing is stored.
        /// </summary>
        // What the page needs besides the run: its owner's trade offers, then the crew runs met in its games.
        private async Task<PokelolRunDto> Complete(PokelolRunDto dto, Player player, CancellationToken cancellationToken)
        {
            if (dto.CanEdit)
            {
                dto.Trades = await PokelolTradeViews.ForRun(this.context, dto.Run, player, cancellationToken);
            }

            return await this.WithMates(dto, cancellationToken);
        }

        private async Task<PokelolRunDto> WithMates(PokelolRunDto dto, CancellationToken cancellationToken)
        {
            var run = dto.Run;
            var puuid = run.Account?.Puuid;
            var matchIds = run.Games.Where(g => !string.IsNullOrEmpty(g.MatchId)).TakeLast(40).Select(g => g.MatchId).Distinct().ToList();
            if (string.IsNullOrEmpty(puuid) || matchIds.Count == 0)
            {
                return dto;
            }

            // Only tracked accounts (a player ID) can own a run; the query is the cheap filter before any run is read.
            var seen = await this.context.LeagueOfLegendsGameParticipants
                .AsNoTracking()
                .Where(p => matchIds.Contains(p.MatchId) && (p.PlayerId != null || p.Puuid == puuid))
                .Select(p => new { p.MatchId, p.Puuid, p.TeamId, p.PlayerId })
                .ToListAsync(cancellationToken);
            var others = seen.Where(p => p.Puuid != puuid).ToList();
            if (others.Count == 0)
            {
                return dto;
            }

            // A run belongs to the tracked account that plays it: only the runs of the players met are read, and only
            // those open while these games were played.
            var playerIds = others.Select(p => p.PlayerId!.Value).Distinct().ToList();
            var myTeam = seen.Where(p => p.Puuid == puuid).GroupBy(p => p.MatchId).ToDictionary(x => x.Key, x => x.First().TeamId);
            var games = run.Games.Where(g => matchIds.Contains(g.MatchId)).ToList();
            var from = games.Min(g => g.EndedOn).AddHours(-2);
            var to = games.Max(g => g.EndedOn).AddHours(2);
            var candidates = await this.context.PokelolRuns
                .AsNoTracking()
                .Include(x => x.Player)
                .Where(x => x.Id != run.Id && playerIds.Contains(x.PlayerId) && x.StartedOn != null && x.StartedOn <= to && (x.EndedOn == null || x.EndedOn >= from))
                .ToListAsync(cancellationToken);
            var puuids = others.Select(p => p.Puuid).ToHashSet();
            foreach (var entity in candidates)
            {
                var other = Read(entity);
                var account = other.Account?.Puuid;
                if (account is null || !puuids.Contains(account))
                {
                    continue;
                }

                foreach (var game in other.Games.Where(g => matchIds.Contains(g.MatchId)))
                {
                    var ally = others.FirstOrDefault(p => p.MatchId == game.MatchId && p.Puuid == account);
                    if (ally is null)
                    {
                        continue;
                    }

                    if (!dto.Mates.TryGetValue(game.MatchId, out var list))
                    {
                        dto.Mates[game.MatchId] = list = new List<PokelolMateDto>();
                    }

                    list.Add(new PokelolMateDto
                    {
                        RunId = entity.Id,
                        Number = other.Number,
                        Mode = other.Mode,
                        Status = other.Status,
                        Player = PokelolRunViews.PlayerRef(entity.Player),
                        Ally = myTeam.TryGetValue(game.MatchId, out var team) && team == ally.TeamId,
                        ChampionId = game.ChampionId,
                        ChampionName = game.ChampionName,
                        Valid = game.Valid,
                        Win = game.Win,
                        Died = game.Died,
                        No = game.No,
                        Rank = other.Rank,
                        Team = other.Team
                            .Select(uid => other.Champions.FirstOrDefault(c => c.Uid == uid))
                            .Where(c => c is not null)
                            .Select(c => new PokelolMateChampionDto { ChampionId = c!.ChampionId, Name = c.Name, Nickname = c.Nickname, SkinNum = c.SkinNum, Level = c.Level, HalfLevel = c.HalfLevel, Shiny = c.Shiny })
                            .ToList(),
                    });
                }
            }

            return dto;
        }

        private async Task<PokelolRun> Load(int runId, CancellationToken cancellationToken)
            => await this.context.PokelolRuns.Include(x => x.Player).FirstOrDefaultAsync(x => x.Id == runId, cancellationToken)
               ?? throw new PokelolEngineException("Run introuvable.", 404, PokelolErrorCodes.RunNotFound);

        private async Task<PokelolRun> LoadOwned(int runId, int playerId, CancellationToken cancellationToken)
        {
            var entity = await this.Load(runId, cancellationToken);
            if (entity.PlayerId != playerId)
            {
                throw new PokelolEngineException("Cette run n’est pas la tienne : tu peux la regarder, pas la jouer.", 403, PokelolErrorCodes.NotOwner);
            }

            return entity;
        }

        private async Task<LeagueOfLegendsRankHistory?> LatestSnapshot(int playerId, string queueType, CancellationToken cancellationToken)
        {
            var latest = await this.context.LeagueOfLegendsRankHistory
                .AsNoTracking()
                .Where(x => x.PlayerId == playerId && x.QueueType == queueType)
                .OrderByDescending(x => x.CreatedOn)
                .FirstOrDefaultAsync(cancellationToken);

            if (latest is null)
            {
                return null;
            }

            var seasons = await this.context.LeagueOfLegendsSeasons
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            return LoLSeasonResolver.LatestInCurrentRankedSeason(new[] { latest }, seasons, DateTime.UtcNow);
        }

        // The document is only read for a run no longer played: its last game may still await its LP.
        private async Task<bool> NeedsRiot(int runId, string status, CancellationToken cancellationToken)
        {
            if (status is "active" or "paused")
            {
                return true;
            }

            var entity = await this.context.PokelolRuns.AsNoTracking().FirstOrDefaultAsync(x => x.Id == runId, cancellationToken);
            return entity is not null && PokelolLpSettlement.NeedsRiot(Read(entity));
        }

        private async Task<PokelolRank?> RankAfter(
            int playerId,
            string puuid,
            string queueType,
            int? rankedQueue,
            DateTime endedOn,
            IReadOnlyList<LoLSeason> seasons,
            CancellationToken cancellationToken)
        {
            var snapshots = await this.context.LeagueOfLegendsRankHistory
                .AsNoTracking()
                .Where(x => x.PlayerId == playerId && x.QueueType == queueType && x.CreatedOn >= endedOn)
                .ToListAsync(cancellationToken);
            if (snapshots.Count == 0)
            {
                return null;
            }

            var ends = await this.context.LeagueOfLegendsGameParticipants
                .AsNoTracking()
                .Where(p => p.Puuid == puuid && p.Game.QueueId == rankedQueue && !p.Game.IsRemake && p.Game.GameEnd > endedOn)
                .Select(p => p.Game.GameEnd)
                .ToListAsync(cancellationToken);
            return PokelolLpSettlement.RankAfter(endedOn, snapshots, ends, seasons);
        }

        private async Task Refresh(int playerId, CancellationToken cancellationToken)
        {
            // A scope of its own: a refresh that fails half-way (Riot down after the rank was read) leaves its changes in
            // its own context, never in the one the run is saved with.
            using var scope = this.scopes.CreateScope();
            try
            {
                var mediator = scope.ServiceProvider.GetRequiredService<ISender>();
                await mediator.Send(new UpdatePlayerSummonerCommand { Player = new Player { Id = playerId } }, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                // Riot being down must not stop the games already imported from counting.
                this.logger.LogWarning(ex, "PokeLoL: refreshing player {PlayerId} from Riot failed, syncing from what is stored.", playerId);
            }
        }

        private async Task AdoptRank(PokelolRunState run, int playerId, DateTime now, CancellationToken cancellationToken)
        {
            if (run.Mode == "normal")
            {
                // A normal run's simulated MMR starts from the player's real Solo/Duo elo when there is one.
                if (!run.MmrSeeded)
                {
                    var solo = await this.CurrentRank(playerId, "solo", cancellationToken);
                    var abs = PokelolRanks.AbsLp(solo);
                    if (abs is not null)
                    {
                        PokelolEngine.SeedMmr(run, abs.Value);
                    }
                }

                return;
            }

            if (run.Rank is null && run.Games.Count == 0)
            {
                var rank = await this.CurrentRank(playerId, run.Mode, cancellationToken);
                if (rank is not null)
                {
                    PokelolEngine.SetRank(run, rank, now);
                }
            }
        }

        private async Task<(string? Message, string? Undo)> ApplyNewGames(PokelolRunState run, DateTime? accessSince, PokelolContext ctx, List<PokelolToast> toasts, CancellationToken cancellationToken)
        {
            var puuid = run.Account?.Puuid;
            if (string.IsNullOrEmpty(puuid))
            {
                return ("Aucun compte Riot lié : renseigne ton Riot ID dans Paramètres.", null);
            }

            if (run.StartedOn is null)
            {
                return (null, null);
            }

            // A run set aside and taken back does not take the games played meanwhile, nor does any run those played
            // while PokeLoL was closed, or before its player was given access.
            var since = PokelolOpening.GamesSince(run.StartedOn.Value, run.ActiveSince, PokelolOpening.OpenSince(), accessSince);
            var seen = run.Processed.Concat(run.Ignored).ToHashSet();
            var candidates = (await this.context.LeagueOfLegendsGameParticipants
                    .AsNoTracking()
                    .Where(p => p.Puuid == puuid && p.Game.GameEnd >= since)
                    .Select(p => new { p.MatchId, p.Game.GameId, p.Game.QueueId, p.Game.GameEnd })
                    .ToListAsync(cancellationToken))
                .Select(x => new { x.MatchId, x.QueueId, x.GameEnd, Id = PokelolGameNormalizer.GameIdOf(new LoLGame { MatchId = x.MatchId, GameId = x.GameId }) })
                .Where(x => !seen.Contains(x.Id))
                .OrderBy(x => x.GameEnd)
                .ToList();

            var rankedQueue = PokelolRuleBook.RankedQueue(run.Mode);
            var queueType = PokelolRuleBook.RankedQueueType(run.Mode);
            var lastRanked = candidates.LastOrDefault(x => rankedQueue is not null && x.QueueId == rankedQueue)?.MatchId;
            var seasons = rankedQueue is not null
                ? await this.context.LeagueOfLegendsSeasons.AsNoTracking().ToListAsync(cancellationToken)
                : new List<LoLSeason>();
            string? undo = null;

            // A game counts as soon as it is imported: its LP follow, in the order of the games.
            var waiting = await this.SettlePendingLp(run, puuid, toasts, ctx.Now, cancellationToken);

            foreach (var candidate in candidates)
            {
                if (!PokelolEngine.IsLive(run))
                {
                    break;
                }

                if (candidate.QueueId is null || (run.Rules.Queues.Count > 0 && !run.Rules.Queues.Contains(candidate.QueueId.Value)))
                {
                    // Summoner's Rift games of another queue are flagged once; ARAM, Arena and the rest never concern the run.
                    if (candidate.QueueId is not null && PokelolRuleBook.QueueFr.ContainsKey(candidate.QueueId.Value))
                    {
                        toasts.AddRange(PokelolEngine.IgnoreGame(run, candidate.Id, candidate.QueueId, ctx.Now).Toasts);
                    }

                    continue;
                }

                var game = await this.context.LeagueOfLegendsGames
                    .AsNoTracking()
                    .Include(g => g.LeagueOfLegendsGameParticipants).ThenInclude(p => p.Stats)
                    .Include(g => g.LeagueOfLegendsGameParticipants).ThenInclude(p => p.RankChange)
                    .Include(g => g.LeagueOfLegendsGameParticipants).ThenInclude(p => p.Challenges)
                    .Include(g => g.LeagueOfLegendsGameTeams)
                    .FirstOrDefaultAsync(g => g.MatchId == candidate.MatchId, cancellationToken);
                if (game is null)
                {
                    continue;
                }

                var kills = await this.context.LeagueOfLegendsGameTimelineEvents
                    .AsNoTracking()
                    .Include(e => e.LoLGameTimelineEventAssists)
                    .Where(e => e.MatchId == candidate.MatchId && e.EventType == "CHAMPION_KILL")
                    .ToListAsync(cancellationToken);

                var age = ctx.Now - game.GameEnd;
                var me = game.LeagueOfLegendsGameParticipants.FirstOrDefault(p => p.Puuid == puuid);
                if (me is null)
                {
                    continue;
                }

                // The kills on each enemy decide the drops: a game is not applied while half of it is still on its way.
                var incomplete = game.LeagueOfLegendsGameParticipants.Count < 10 || (kills.Count == 0 && me.Kills > 0);
                if (incomplete && age < IncompleteWait)
                {
                    return ("Game détectée : import en cours…", undo);
                }

                var normalized = PokelolGameNormalizer.Normalize(game, puuid, kills);
                if (normalized is null)
                {
                    continue;
                }

                if (rankedQueue is not null && game.QueueId == rankedQueue && !normalized.Remake && queueType is not null)
                {
                    if (waiting)
                    {
                        // A game before it still awaits its LP: this one's are settled after them.
                        normalized.LpPending = true;
                    }
                    else if (me.RankChange is not null)
                    {
                        normalized.LpDelta = me.RankChange.LeaguePointsChange;
                        normalized.RankAfter = new PokelolRank { Tier = me.RankChange.TierAfter, Division = me.RankChange.RankAfter, Lp = me.RankChange.LeaguePointsAfter };
                    }
                    else if (age < LpWait)
                    {
                        // Counted now, without waiting for Riot: its LP are settled once known (SettlePendingLp).
                        normalized.LpPending = true;
                        waiting = true;
                    }
                    else if (candidate.MatchId == lastRanked)
                    {
                        // LP never pinned to the game: the last game takes the rank read after it, the engine
                        // works out the difference — unless a ranked season reset occurred since the run's last rank.
                        normalized.RankAfter = await this.RankAfter(run.PlayerId, puuid, queueType, rankedQueue, game.GameEnd, seasons, cancellationToken);
                        normalized.SeasonReset = PokelolLpSettlement.CrossedSeasonReset(run, null, game.GameEnd, seasons);
                    }
                }

                var before = PokelolJson.Write(run);
                var outcome = PokelolEngine.ApplyGame(run, normalized, ctx);
                toasts.AddRange(outcome.Toasts);
                if (outcome.Game is not null)
                {
                    undo = before;
                }
            }

            return (waiting ? "Dernière game comptée : ses LP arrivent dès que Riot les donne." : null, undo);
        }

        // The LP of the games counted before Riot gave them, in their order: pinned on the game once known; past LpWait,
        // the run's last ranked game takes the rank read after it, unless the account played another ranked game before that
        // reading, and the others none, as a game applied late would.
        // True while one still waits (the games after it wait behind it).
        private async Task<bool> SettlePendingLp(PokelolRunState run, string puuid, List<PokelolToast> toasts, DateTime now, CancellationToken cancellationToken)
        {
            var pending = run.Games.Where(g => g.LpPending).OrderBy(g => g.No).ToList();
            if (pending.Count == 0)
            {
                return false;
            }

            var matchIds = pending.Select(g => g.MatchId).ToList();
            var changes = await this.context.LeagueOfLegendsGameParticipants
                .AsNoTracking()
                .Where(p => p.Puuid == puuid && matchIds.Contains(p.MatchId) && p.RankChange != null)
                .Select(p => new { p.MatchId, p.RankChange!.LeaguePointsChange, p.RankChange.TierAfter, p.RankChange.RankAfter, p.RankChange.LeaguePointsAfter })
                .ToListAsync(cancellationToken);
            var rankedQueue = PokelolRuleBook.RankedQueue(run.Mode);
            var queueType = PokelolRuleBook.RankedQueueType(run.Mode);
            var seasons = await this.context.LeagueOfLegendsSeasons.AsNoTracking().ToListAsync(cancellationToken);

            foreach (var rec in pending)
            {
                var change = changes.FirstOrDefault(c => c.MatchId == rec.MatchId);
                int? delta = null;
                PokelolRank? after = null;
                var seasonReset = false;
                if (change is not null)
                {
                    delta = change.LeaguePointsChange;
                    after = new PokelolRank { Tier = change.TierAfter, Division = change.RankAfter, Lp = change.LeaguePointsAfter };
                }
                else if (now - rec.EndedOn < LpWait)
                {
                    return true;
                }
                else if (queueType is not null && !run.Games.Any(g => g.No > rec.No && g.QueueId == rankedQueue))
                {
                    after = await this.RankAfter(run.PlayerId, puuid, queueType, rankedQueue, rec.EndedOn, seasons, cancellationToken);
                    seasonReset = PokelolLpSettlement.CrossedSeasonReset(run, rec.No, rec.EndedOn, seasons);
                }

                toasts.AddRange(PokelolEngine.SettleLp(run, rec, delta, after, now, seasonReset).Toasts);
            }

            return false;
        }
    }
}
