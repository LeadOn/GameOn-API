// <copyright file="GetNuzlolLiveStatusQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolLiveStatus
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Common.Interfaces;
    using GameOn.External.DataDragon.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetNuzlolLiveStatusQueryHandler class.
    /// </summary>
    public class GetNuzlolLiveStatusQueryHandler : IRequestHandler<GetNuzlolLiveStatusQuery, NuzlolLiveStatusDto>
    {
        // Far above the five enemies of a game: only there to refuse a body that is not a game.
        private const int MaxEnemies = 10;

        // Six item slots, the trinket and the role-bound item (a bot laner's boots once the role quest is done).
        private const int MaxItems = 8;

        private readonly IApplicationDbContext context;
        private readonly IDataDragonService dataDragon;
        private readonly INuzlolRunService runs;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetNuzlolLiveStatusQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="dataDragon">Data Dragon client.</param>
        /// <param name="runs">Run service.</param>
        /// <param name="mediator">Mediator.</param>
        public GetNuzlolLiveStatusQueryHandler(IApplicationDbContext context, IDataDragonService dataDragon, INuzlolRunService runs, ISender mediator)
        {
            this.context = context;
            this.dataDragon = dataDragon;
            this.runs = runs;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<NuzlolLiveStatusDto> Handle(GetNuzlolLiveStatusQuery request, CancellationToken cancellationToken)
        {
            var player = await NuzlolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);

            // One run is played per queue: the game goes to the run of its queue.
            var actives = await this.context.NuzlolRuns
                .AsNoTracking()
                .Where(x => x.PlayerId == player.Id && x.Status == "active")
                .OrderByDescending(x => x.Number)
                .ToListAsync(cancellationToken);
            var queue = request.Live.QueueId;
            var entity = (queue is > 0 ? actives.FirstOrDefault(x => NuzlolRuleBook.ModeQueues(x.Mode).Contains(queue.Value)) : null) ?? actives.FirstOrDefault();
            if (entity is null)
            {
                return new NuzlolLiveStatusDto { Reason = "Aucune run en cours : la game ne comptera pas." };
            }

            var run = NuzlolJson.ReadRun(entity.State);
            var catalog = await this.dataDragon.GetCatalog(cancellationToken);
            var live = request.Live;
            var enemies = live.Enemies.Take(MaxEnemies).ToList();
            var me = catalog.ChampionById(live.ChampionId);
            var played = me is null
                ? null
                : NuzlolEngine.TeamChamps(run).FirstOrDefault(c => c.Status == "alive" && c.Key == me.Key);

            // The champion an armed Poké Ball is thrown at: the first one not in the run seen killed, in a game that counts.
            var held = run.Champions.Select(c => c.Key).ToHashSet();
            int Rolls(NuzlolLiveEnemyDto enemy) => NuzlolRuleBook.DropRolls(run.Rules, enemy.KillsByMe, enemy.AssistsByMe, live.Position);
            var ballKey = run.LiveSkins?.GameId == live.GameId ? run.LiveSkins?.BallKey : null;
            if (run.BallArmed && ballKey is null && played is not null)
            {
                ballKey = enemies.Where(e => Rolls(e) > 0).OrderByDescending(e => e.KillsByMe > 0).Select(e => catalog.ChampionById(e.ChampionId)?.Key).FirstOrDefault(key => key is not null && !held.Contains(key));
            }

            // The skins the enemies wear: a kill drop takes the one of the champion killed, and only the client
            // knows it. Remembered on the run until the game is applied.
            if (!string.IsNullOrWhiteSpace(live.GameId))
            {
                var skins = new Dictionary<string, int>();
                foreach (var enemy in enemies)
                {
                    var meta = catalog.ChampionById(enemy.ChampionId);
                    if (meta is not null && enemy.SkinNum is > 0 && meta.Skins.Any(s => s.Num == enemy.SkinNum))
                    {
                        skins[meta.Key] = enemy.SkinNum.Value;
                    }
                }

                if (skins.Count > 0 || ballKey is not null)
                {
                    await this.runs.RememberLiveSkins(entity.Id, live.GameId, skins, ballKey, cancellationToken);
                }
            }

            // A game of another queue (Flex in a Solo/Duo run…) does not count: no drop, no capture.
            if (live.QueueId is > 0 && run.Rules.Queues.Count > 0 && !run.Rules.Queues.Contains(live.QueueId.Value))
            {
                return new NuzlolLiveStatusDto { Reason = "Cette partie n’est pas dans la file de ta run : elle ne comptera pas." };
            }

            // A resting champion plays all the same when nobody else could be: resting too, or not owned in League.
            var ownedInLeague = played is not null && NuzlolRuleBook.IsResting(played)
                ? (await this.runs.CreateContext(player.Id, run.Account?.Puuid, cancellationToken)).OwnedChampions
                : null;
            if (played is not null && NuzlolRuleBook.BlockedByRest(run, played, ownedInLeague))
            {
                var games = $"{played.RestLeft} game{(played.RestLeft > 1 ? "s" : string.Empty)}";
                return new NuzlolLiveStatusDto { Reason = $"{NuzlolEngine.Display(played)} se repose (encore {games} sans lui) : la game ne comptera pas." };
            }

            if (played is not null && run.Rules.CheckBuild && !played.Shiny && !played.Kit.Recorded)
            {
                return new NuzlolLiveStatusDto { Reason = $"Le build de {NuzlolEngine.Display(played)} n’est pas encore fixé : la game ne comptera pas." };
            }

            if (me is null || played is null)
            {
                return new NuzlolLiveStatusDto
                {
                    Reason = me is null ? null : $"{me.Name} n’est pas dans ton équipe : la game ne comptera pas.",
                };
            }

            var status = new NuzlolLiveStatusDto
            {
                Counts = true,
                Capture = NuzlolEngine.NextIsCapture(run),
                DropOnDefeat = run.Rules.DropOnDefeat,
                Event = NuzlolEngine.NextIsCapture(run) ? NuzlolRuleBook.CaptureEvent() : run.NextEvent,
                Build = LiveBuild(played, NuzlolEngine.NextIsCapture(run) ? null : run.NextEvent?.Item),
                Version = catalog.Version,
            };

            // The items held, against the build (desktop app): a warning, the game being judged on the items it ends with.
            if (live.Items is not null && !string.IsNullOrWhiteSpace(live.GameId))
            {
                status.ItemWarning = await this.runs.CheckLiveItems(entity.Id, played.Key, live.GameId, live.GameTime, live.Items.Take(MaxItems).ToList(), catalog, cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(live.GameId))
            {
                return status;
            }

            // The very draw the engine makes at the end of the game, on the same seed: what drops now is what
            // the run will get (the end of the game reads the position from Riot, the live client may not tell it).
            foreach (var enemy in enemies)
            {
                var meta = catalog.ChampionById(enemy.ChampionId);
                if (meta is null || held.Contains(meta.Key))
                {
                    continue;
                }

                if (meta.Key == ballKey || NuzlolRuleBook.DropHit(run.Rules, live.GameId, meta.Key, Rolls(enemy)) > 0)
                {
                    status.Drops.Add(new NuzlolChampionRef { Key = meta.Key, Id = meta.Id, Name = meta.Name });
                }
            }

            return status;
        }

        // The run read here is never saved: its kits can be handed over as they are. The item the game's objective asks for
        // is part of the build in this game.
        private static NuzlolLiveBuild LiveBuild(NuzlolChampion played, int? objectiveItem) => new NuzlolLiveBuild
        {
            Uid = played.Uid,
            ChampionId = played.ChampionId,
            Name = NuzlolEngine.Display(played),
            Level = played.Level,
            Shiny = played.Shiny,
            Archetype = played.Build,
            Kit = played.Kit,
            Kit2 = played.Kit2,
            ExtraItems = objectiveItem is int asked && !played.ExtraItems.Contains(asked) ? played.ExtraItems.Append(asked).ToList() : played.ExtraItems.ToList(),
            ExtraKeystone = played.ExtraKeystone,
            ExtraPage = played.ExtraPage,
        };
    }
}
