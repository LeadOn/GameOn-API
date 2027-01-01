// <copyright file="GetPokelolLiveStatusQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolLiveStatus
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using GameOn.External.DataDragon.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetPokelolLiveStatusQueryHandler class.
    /// </summary>
    public class GetPokelolLiveStatusQueryHandler : IRequestHandler<GetPokelolLiveStatusQuery, PokelolLiveStatusDto>
    {
        // Far above the five enemies of a game: only there to refuse a body that is not a game.
        private const int MaxEnemies = 10;

        // Six item slots, the trinket and the role-bound item (a bot laner's boots once the role quest is done).
        private const int MaxItems = 8;

        // Ten bans and nine other players: far above, only there to refuse a body that is not a champion select.
        private const int MaxUnavailable = 40;

        private readonly IApplicationDbContext context;
        private readonly IDataDragonService dataDragon;
        private readonly IPokelolRunService runs;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolLiveStatusQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="dataDragon">Data Dragon client.</param>
        /// <param name="runs">Run service.</param>
        /// <param name="mediator">Mediator.</param>
        public GetPokelolLiveStatusQueryHandler(IApplicationDbContext context, IDataDragonService dataDragon, IPokelolRunService runs, ISender mediator)
        {
            this.context = context;
            this.dataDragon = dataDragon;
            this.runs = runs;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<PokelolLiveStatusDto> Handle(GetPokelolLiveStatusQuery request, CancellationToken cancellationToken)
        {
            var player = await PokelolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);

            // One run is played per queue: the game goes to the run of its queue.
            var actives = await this.context.PokelolRuns
                .AsNoTracking()
                .Where(x => x.PlayerId == player.Id && x.Status == "active")
                .OrderByDescending(x => x.Number)
                .ToListAsync(cancellationToken);
            var queue = request.Live.QueueId;
            var entity = (queue is > 0 ? actives.FirstOrDefault(x => PokelolRuleBook.ModeQueues(x.Mode).Contains(queue.Value)) : null) ?? actives.FirstOrDefault();
            if (entity is null)
            {
                return new PokelolLiveStatusDto { Reason = "Aucune run en cours : la game ne comptera pas." };
            }

            var run = PokelolJson.ReadRun(entity.State);
            var catalog = await this.dataDragon.GetCatalog(cancellationToken);
            var live = request.Live;
            var enemies = live.Enemies.Take(MaxEnemies).ToList();
            var me = catalog.ChampionById(live.ChampionId);
            var played = me is null
                ? null
                : PokelolEngine.TeamChamps(run).FirstOrDefault(c => c.Status == "alive" && c.Key == me.Key);

            // A champion resting or frozen plays all the same when nobody else could be, and a game played off the team counts when
            // nobody of the team could be: out, banned, taken, or not owned in League.
            var ownedInLeague = me is not null && (played is null || PokelolRuleBook.IsOut(played))
                ? (await this.runs.CreateContext(player.Id, run.Account?.Puuid, cancellationToken)).OwnedChampions
                : null;
            var told = run.LiveSkins?.GameId == live.GameId ? run.LiveSkins : null;
            var ownBan = live.OwnBan is { } banned ? PokelolRuleBook.KeyOf(banned) : told?.OwnBan;
            var teamBans = (live.TeamBans ?? new List<int>()).Take(MaxUnavailable).Select(PokelolRuleBook.KeyOf).ToList();
            var gone = run.Version >= PokelolEngine.RulesV6 && live.Unavailable is { } unavailable
                ? PokelolRuleBook.Unpickable(unavailable.Take(MaxUnavailable).Select(PokelolRuleBook.KeyOf), teamBans, ownBan)
                : null;
            var offTeam = me is not null && played is null && PokelolRuleBook.MustPlayOffTeam(run, ownedInLeague, gone);

            // The champion an armed Poké Ball is thrown at: the first one not in the run seen killed, in a game that counts.
            var held = run.Champions.Select(c => c.Key).ToHashSet();
            int Rolls(PokelolLiveEnemyDto enemy) => PokelolRuleBook.DropRolls(run.Rules, enemy.KillsByMe, enemy.AssistsByMe, live.Position);
            var launchedOn = DateTime.UtcNow.AddSeconds(-live.GameTime);
            var ballKey = told?.BallKey;
            var factor = PokelolRuleBook.DropFactor(run, played, launchedOn);
            if (run.BallArmed && ballKey is null && factor > 0 && (played is not null || offTeam))
            {
                ballKey = enemies.Where(e => Rolls(e) > 0).OrderByDescending(e => e.KillsByMe > 0).Select(e => catalog.ChampionById(e.ChampionId)?.Key).FirstOrDefault(key => key is not null && !held.Contains(key));
            }

            // The skins the enemies wear (a kill drop takes the one of the champion killed), the autofill asked by the fog and the
            // player's own ban: only the client knows them. Remembered on the run until the game is applied.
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

                var autofill = PokelolEngine.SkyOf(run, launchedOn)?.Kind == "fog" ? live.Autofill ?? told?.Autofill : null;
                if (skins.Count > 0 || ballKey is not null || autofill is not null || ownBan is not null)
                {
                    await this.runs.RememberLiveSkins(entity.Id, new PokelolLiveSkins { GameId = live.GameId, Skins = skins, BallKey = ballKey, Autofill = autofill, OwnBan = ownBan }, cancellationToken);
                }
            }

            // A game of another queue (Flex in a Solo/Duo run…) does not count: no drop, no capture.
            if (live.QueueId is > 0 && run.Rules.Queues.Count > 0 && !run.Rules.Queues.Contains(live.QueueId.Value))
            {
                return new PokelolLiveStatusDto { Reason = "Cette partie n’est pas dans la file de ta run : elle ne comptera pas." };
            }

            if (played is not null && PokelolRuleBook.IsBlocked(run, played, ownedInLeague, gone))
            {
                return new PokelolLiveStatusDto { Reason = $"{PokelolEngine.OutText(played)} : la game ne comptera pas." };
            }

            if (played is not null && run.Rules.CheckBuild && !PokelolRuleBook.IsPrivileged(run, played.Shiny) && !played.Kit.Recorded)
            {
                return new PokelolLiveStatusDto { Reason = $"Le build de {PokelolEngine.Display(played)} n’est pas encore fixé : la game ne comptera pas." };
            }

            if (me is null || (played is null && !offTeam))
            {
                // Without the champion select, the bans are only known at the end of the game.
                var unless = gone is null && run.Version >= PokelolEngine.RulesV6 ? ", sauf si personne de ton équipe n’était jouable" : string.Empty;
                return new PokelolLiveStatusDto
                {
                    Reason = me is null ? null : $"{me.Name} n’est pas dans ton équipe{PokelolEngine.GivenUpText(run, ownedInLeague, gone, teamBans, ownBan)} : la game ne comptera pas{unless}.",
                };
            }

            var worth = PokelolEngine.EventOf(run, launchedOn);
            var status = new PokelolLiveStatusDto
            {
                Counts = true,
                OffTeam = offTeam,
                Capture = worth?.Kind == "capture",
                DropOnDefeat = run.Rules.DropOnDefeat,
                Event = worth,
                Build = played is null ? null : LiveBuild(run, played, worth?.Item),
                Version = catalog.Version,
                Nemesis = PokelolEngine.Nemesis(run) is { Id: { } id } nemesis && enemies.Any(e => catalog.ChampionById(e.ChampionId)?.Id == id) ? nemesis : null,
            };

            // The items held, against the build (desktop app): a warning, the game being judged on the items it ends with.
            if (played is not null && live.Items is not null && !string.IsNullOrWhiteSpace(live.GameId))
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

                if (meta.Key == ballKey || PokelolRuleBook.DropHit(run.Rules, live.GameId, meta.Key, Rolls(enemy), factor) > 0)
                {
                    status.Drops.Add(new PokelolChampionRef { Key = meta.Key, Id = meta.Id, Name = meta.Name });
                }
            }

            return status;
        }

        // The run read here is never saved: its kits can be handed over as they are. The item the game's objective asks for
        // is part of the build in this game.
        private static PokelolLiveBuild LiveBuild(PokelolRunState run, PokelolChampion played, int? objectiveItem) => new PokelolLiveBuild
        {
            Uid = played.Uid,
            ChampionId = played.ChampionId,
            Name = PokelolEngine.Display(played),
            Level = played.Level,
            Shiny = PokelolRuleBook.IsPrivileged(run, played.Shiny),
            Archetype = played.Build,
            Kit = played.Kit,
            Kit2 = played.Kit2,
            ExtraItems = objectiveItem is int asked && !played.ExtraItems.Contains(asked) ? played.ExtraItems.Append(asked).ToList() : played.ExtraItems.ToList(),
            ExtraKeystone = played.ExtraKeystone,
            ExtraPage = played.ExtraPage,
        };
    }
}
