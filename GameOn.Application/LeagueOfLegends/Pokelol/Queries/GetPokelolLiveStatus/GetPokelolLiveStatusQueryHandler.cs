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
            var entity = await this.context.PokelolRuns
                .AsNoTracking()
                .Where(x => x.PlayerId == player.Id && x.Status == "active")
                .OrderByDescending(x => x.Number)
                .FirstOrDefaultAsync(cancellationToken);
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

                if (skins.Count > 0)
                {
                    await this.runs.RememberLiveSkins(entity.Id, live.GameId, skins, cancellationToken);
                }
            }

            // A game of another queue (Flex in a Solo/Duo run…) does not count: no drop, no capture.
            if (live.QueueId is > 0 && run.Rules.Queues.Count > 0 && !run.Rules.Queues.Contains(live.QueueId.Value))
            {
                return new PokelolLiveStatusDto { Reason = "Cette partie n’est pas dans la file de ta run : elle ne comptera pas." };
            }

            if (played is not null && run.Rules.CheckBuild && !played.Shiny && !played.Kit.Recorded)
            {
                return new PokelolLiveStatusDto { Reason = $"Le build de {PokelolEngine.Display(played)} n’est pas encore fixé : la game ne comptera pas." };
            }

            if (me is null || played is null)
            {
                return new PokelolLiveStatusDto
                {
                    Reason = me is null ? null : $"{me.Name} n’est pas dans ton équipe : la game ne comptera pas.",
                };
            }

            var status = new PokelolLiveStatusDto
            {
                Counts = true,
                Capture = run.Rounds.Pending > 0,
                DropOnDefeat = run.Rules.DropOnDefeat,
                Event = run.Rounds.Pending > 0 ? PokelolRuleBook.CaptureEvent() : run.NextEvent,
                Whim = PokelolRuleBook.IsCapricious(run, played) ? played.Whim : null,
                WhimKit = PokelolRuleBook.IsCapricious(run, played) ? played.WhimKit : null,
            };

            if (run.Rules.KillDropChance <= 0 || string.IsNullOrWhiteSpace(live.GameId))
            {
                return status;
            }

            // The very draw the engine makes at the end of the game, on the same seed: what drops now is what
            // the run will get.
            var owned = run.Champions.Select(c => c.Key).ToHashSet();
            foreach (var enemy in enemies)
            {
                var meta = catalog.ChampionById(enemy.ChampionId);
                if (meta is null || owned.Contains(meta.Key))
                {
                    continue;
                }

                for (var n = 1; n <= Math.Min(enemy.KillsByMe, 50); n++)
                {
                    if (PokelolRandom.KillDropRoll(live.GameId, meta.Key, n, run.Rules.KillDropChance))
                    {
                        status.Drops.Add(new PokelolChampionRef { Key = meta.Key, Id = meta.Id, Name = meta.Name });
                        break;
                    }
                }
            }

            return status;
        }
    }
}
