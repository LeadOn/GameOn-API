// <copyright file="PokelolBaseKitProvider.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using System.Collections.Concurrent;
    using System.Text.Json;
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;
    using GameOn.External.OpGg.Interfaces;
    using GameOn.External.OpGg.Models;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Base builds from OP.GG, drawn among every build a champion is really played with.
    /// </summary>
    public class PokelolBaseKitProvider : IPokelolBaseKitProvider
    {
        // The OP.GG builds of every champion, shipped with the API (scripts/generate_pokelol_build_snapshot.cs): a build
        // always exists, even when OP.GG is down. Stored as pools already built, finished items only.
        private static readonly Lazy<Dictionary<string, List<PokelolPositionPool>>> Snapshot = new Lazy<Dictionary<string, List<PokelolPositionPool>>>(ReadSnapshot);

        // The build lists OP.GG gave since the API started: fresher than the snapshot. The lists, not the builds
        // drawn: every run draws its own.
        private static readonly ConcurrentDictionary<string, List<OpggPositionBuilds>> Learned = new ConcurrentDictionary<string, List<OpggPositionBuilds>>();

        // After a failure, OP.GG is left alone for a while: every sync would otherwise pay its timeout again.
        private static DateTime failedUntil = DateTime.MinValue;

        private readonly IOpggBuildService opgg;
        private readonly ILogger<PokelolBaseKitProvider> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="PokelolBaseKitProvider"/> class.
        /// </summary>
        /// <param name="opgg">OP.GG client.</param>
        /// <param name="logger">Logger.</param>
        public PokelolBaseKitProvider(IOpggBuildService opgg, ILogger<PokelolBaseKitProvider> logger)
        {
            this.opgg = opgg;
            this.logger = logger;
        }

        /// <inheritdoc/>
        public bool Ensure(PokelolRunState run, PokelolContext ctx)
        {
            var changed = PokelolEngine.EnsureKits(run, key => Known(run, key, ctx.Catalog), ctx.Catalog);

            // A whim drawn before whims came with a build gets one, so its items and runes are imposed as well.
            foreach (var champion in run.Champions.Where(c => c.Status == "alive" && c.Whim is not null && c.WhimKit is null))
            {
                champion.WhimKit = this.WhimKit(run, champion, champion.Whim!, $"{champion.Uid}:{champion.Stats.Games}", ctx.Catalog);
                changed |= champion.WhimKit is not null;
            }

            return changed;
        }

        /// <inheritdoc/>
        public PokelolKit? WhimKit(PokelolRunState run, PokelolChampion champion, string archetype, string seed, DataDragonCatalog catalog)
            => PokelolBuildPool.WhimDraw(archetype, PoolOf(champion.Key, catalog) ?? new List<PokelolPositionPool>(), Snapshot.Value, $"whim:{run.PlayerId}:{run.Number}:{seed}", catalog);

        /// <inheritdoc/>
        public async Task<bool> Fill(PokelolRunState run, PokelolContext ctx, CancellationToken cancellationToken)
        {
            var catalog = ctx.Catalog;
            var changed = this.Ensure(run, ctx);
            if (DateTime.UtcNow < failedUntil)
            {
                return changed;
            }

            // Bounded as a whole: a slow OP.GG must not hold the run's lock for long.
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            budget.CancelAfter(TimeSpan.FromSeconds(15));

            try
            {
                foreach (var option in run.StarterOptions.Where(o => !o.Shiny && PokelolEngine.ProvisionalKit(o.Kit, 0)))
                {
                    var found = await this.BaseKit(run, option.Key, catalog, budget.Token);
                    if (found is not null)
                    {
                        (option.Kit, option.Build) = PokelolEngine.BaseKitFor(found, null, catalog, option.Build);
                        changed = true;
                    }
                }

                foreach (var wheel in run.Wheels.Where(w => w.Status == "spun" && w.Result is not null && w.Winner is not null && !w.Result.Shiny && PokelolEngine.ProvisionalKit(w.Result.Kit, 0)))
                {
                    var result = wheel.Result!;
                    var key = wheel.Candidates[wheel.Winner!.Value].Key;
                    var found = await this.BaseKit(run, key, catalog, budget.Token);
                    if (found is not null)
                    {
                        (result.Kit, result.Build) = PokelolEngine.BaseKitFor(found, null, catalog, result.Build);
                        changed = true;
                    }
                }

                foreach (var champion in run.Champions.Where(c => c.Status == "alive" && !c.Shiny && c.PendingRecord is null && PokelolEngine.ProvisionalKit(c.Kit, c.Stats.Games)))
                {
                    var found = await this.BaseKit(run, champion.Key, catalog, budget.Token);
                    if (found is not null && PokelolEngine.SetBaseKit(run, champion, found, null, catalog, ctx.Now))
                    {
                        changed = true;
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                // Best effort: every champion already has a memorised build (Ensure). Whatever was found before the
                // failure is kept.
                failedUntil = DateTime.UtcNow.AddMinutes(2);
                this.logger.LogWarning(ex, "PokeLoL: OP.GG base builds unavailable, retrying in 2 minutes.");
            }

            return changed;
        }

        // The memorised build of a champion for this run: drawn from the last list OP.GG gave, or the snapshot's.
        private static PokelolKit? Known(PokelolRunState run, string key, DataDragonCatalog catalog)
        {
            var pool = PoolOf(key, catalog);
            return pool is null ? null : PokelolBuildPool.Draw(pool, PokelolBuildPool.Seed(run, key), "snapshot", catalog);
        }

        // The builds memorised for a champion: the last list OP.GG gave, or the snapshot's.
        private static List<PokelolPositionPool>? PoolOf(string key, DataDragonCatalog catalog)
            => Learned.TryGetValue(key, out var learned) ? PokelolBuildPool.Build(learned, catalog) : Snapshot.Value.GetValueOrDefault(key);

        private static Dictionary<string, List<PokelolPositionPool>> ReadSnapshot()
        {
            using var stream = typeof(PokelolBaseKitProvider).Assembly.GetManifestResourceStream("PokelolBuildSnapshot.json");
            if (stream is null)
            {
                return new Dictionary<string, List<PokelolPositionPool>>();
            }

            var doc = JsonSerializer.Deserialize<SnapshotFile>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return doc?.Champions ?? new Dictionary<string, List<PokelolPositionPool>>();
        }

        private async Task<PokelolKit?> BaseKit(PokelolRunState run, string championKey, DataDragonCatalog catalog, CancellationToken cancellationToken)
        {
            var positions = (await this.opgg.GetChampionBuilds(championKey, cancellationToken)).ToList();
            var pool = PokelolBuildPool.Build(positions, catalog);
            if (pool.Count == 0)
            {
                return null;
            }

            Learned[championKey] = positions;
            return PokelolBuildPool.Draw(pool, PokelolBuildPool.Seed(run, championKey), "opgg", catalog);
        }

        private sealed class SnapshotFile
        {
            public Dictionary<string, List<PokelolPositionPool>> Champions { get; set; } = new Dictionary<string, List<PokelolPositionPool>>();
        }
    }
}
