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
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Base builds from OP.GG.
    /// </summary>
    public class PokelolBaseKitProvider : IPokelolBaseKitProvider
    {
        // The role that suits an archetype best, to keep the archetype announced when the champion is played at
        // several roles.
        private static readonly Dictionary<string, string[]> RoleFor = new Dictionary<string, string[]>
        {
            ["Support"] = new[] { "SUPPORT" },
            ["AP"] = new[] { "MID", "SUPPORT", "TOP", "JUNGLE" },
            ["Critique"] = new[] { "ADC" },
            ["On-hit"] = new[] { "ADC", "TOP" },
            ["Létalité"] = new[] { "MID", "JUNGLE", "TOP" },
            ["Bruiser"] = new[] { "TOP", "JUNGLE" },
            ["Tank"] = new[] { "TOP", "SUPPORT", "JUNGLE" },
            ["AD"] = new[] { "TOP", "ADC" },
        };

        private static readonly Dictionary<string, string> RoleFr = new Dictionary<string, string>
        {
            ["TOP"] = "Top",
            ["JUNGLE"] = "Jungle",
            ["MID"] = "Mid",
            ["ADC"] = "ADC",
            ["SUPPORT"] = "Support",
        };

        // The OP.GG builds of every champion, shipped with the API: a build always exists, even when OP.GG is down.
        private static readonly Lazy<Dictionary<string, PokelolKit>> Snapshot = new Lazy<Dictionary<string, PokelolKit>>(ReadSnapshot);

        // The builds OP.GG gave since the API started: fresher than the snapshot.
        private static readonly ConcurrentDictionary<string, PokelolKit> Learned = new ConcurrentDictionary<string, PokelolKit>();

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
        public bool Ensure(PokelolRunState run, PokelolContext ctx) => PokelolEngine.EnsureKits(run, Known, ctx.Catalog);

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
                    var found = await this.BaseKit(option.Key, option.Build, catalog, budget.Token);
                    if (found is not null)
                    {
                        (option.Kit, option.Build) = PokelolEngine.BaseKitFor(found.Value.Kit, found.Value.Archetype, catalog, option.Build);
                        changed = true;
                    }
                }

                foreach (var wheel in run.Wheels.Where(w => w.Status == "spun" && w.Result is not null && w.Winner is not null && !w.Result.Shiny && PokelolEngine.ProvisionalKit(w.Result.Kit, 0)))
                {
                    var result = wheel.Result!;
                    var key = wheel.Candidates[wheel.Winner!.Value].Key;
                    var found = await this.BaseKit(key, result.Build, catalog, budget.Token);
                    if (found is not null)
                    {
                        (result.Kit, result.Build) = PokelolEngine.BaseKitFor(found.Value.Kit, found.Value.Archetype, catalog, result.Build);
                        changed = true;
                    }
                }

                foreach (var champion in run.Champions.Where(c => c.Status == "alive" && !c.Shiny && c.PendingRecord is null && PokelolEngine.ProvisionalKit(c.Kit, c.Stats.Games)))
                {
                    var found = await this.BaseKit(champion.Key, champion.Build, catalog, budget.Token);
                    if (found is not null && PokelolEngine.SetBaseKit(run, champion, found.Value.Kit, found.Value.Archetype, catalog, ctx.Now))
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

        private static PokelolKit? Known(string key) => Learned.TryGetValue(key, out var kit) ? kit : Snapshot.Value.GetValueOrDefault(key);

        private static Dictionary<string, PokelolKit> ReadSnapshot()
        {
            using var stream = typeof(PokelolBaseKitProvider).Assembly.GetManifestResourceStream("PokelolBuildSnapshot.json");
            if (stream is null)
            {
                return new Dictionary<string, PokelolKit>();
            }

            var doc = JsonSerializer.Deserialize<SnapshotFile>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return doc?.Kits ?? new Dictionary<string, PokelolKit>();
        }

        private async Task<(PokelolKit Kit, string? Archetype)?> BaseKit(string championKey, string? archetype, DataDragonCatalog catalog, CancellationToken cancellationToken)
        {
            var roles = await this.opgg.GetChampionRoles(championKey, cancellationToken);
            var played = roles.Where(r => r.RoleRate >= 0.1).ToList();
            var want = archetype is not null && RoleFor.TryGetValue(archetype, out var w) ? w : Array.Empty<string>();
            var role = played.FirstOrDefault(r => want.Contains(r.Name))?.Name
                ?? played.FirstOrDefault()?.Name
                ?? roles.FirstOrDefault()?.Name
                ?? want.FirstOrDefault()
                ?? "MID";

            var build = await this.opgg.GetChampionBuild(championKey, role, cancellationToken);
            if (build is null)
            {
                return null;
            }

            var items = build.Items
                .Where(id => id > 0 && (catalog.Items.Count == 0 || PokelolArchetypes.IsFinishedItem(id, catalog)))
                .Distinct()
                .Take(6)
                .ToList();
            if (items.Count == 0)
            {
                return null;
            }

            int? keystone = build.Perks.Count > 0 ? build.Perks[0] : null;
            var kit = new PokelolKit
            {
                Items = items,
                Keystone = keystone,
                Page = new PokelolRunePage { Keystone = keystone, Primary = build.PrimaryStyle, Sub = build.SubStyle, Perks = build.Perks, Shards = build.Shards },
                From = "opgg",
                Role = RoleFr.TryGetValue(role, out var fr) ? fr : role,
            };

            Learned[championKey] = kit;
            return (kit, role == "SUPPORT" ? "Support" : null);
        }

        private sealed class SnapshotFile
        {
            public Dictionary<string, PokelolKit> Kits { get; set; } = new Dictionary<string, PokelolKit>();
        }
    }
}
