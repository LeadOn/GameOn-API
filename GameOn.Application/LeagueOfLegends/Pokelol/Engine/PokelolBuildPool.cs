// <copyright file="PokelolBuildPool.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;
    using GameOn.External.OpGg.Models;

    /// <summary>
    /// Every build a champion is really played with, and the draw of the one imposed. A champion keeps the positions
    /// it is played at (a share of its games), each with several starts of item paths, the late items players finish
    /// them with and several keystones; the draw picks a position, a start, the late items completing it (weighted
    /// by how often they are built) and a rune page, from the run's seed: the same run always draws the same build
    /// for a champion, whichever tab or reload asks.
    /// </summary>
    public static class PokelolBuildPool
    {
        /// <summary>
        /// Share of a champion's games a position needs to count (Annie support, about one game in ten, does).
        /// </summary>
        public const double MinPositionShare = 0.05;

        /// <summary>
        /// Games a position needs on the patch to count, whatever its share: below it OP.GG's builds are noise.
        /// </summary>
        public const long MinPositionGames = 300;

        /// <summary>
        /// Pick rate an item path needs to be drawn (the most picked one always is).
        /// </summary>
        public const double MinCorePickRate = 0.015;

        /// <summary>
        /// Item paths kept per position.
        /// </summary>
        public const int MaxItemSets = 4;

        /// <summary>
        /// Pick rate a pair of boots needs to alternate with the most picked one.
        /// </summary>
        public const double MinBootsPickRate = 0.2;

        /// <summary>
        /// Share of a position's games that must end with the support item for it to be part of the builds.
        /// </summary>
        public const double MinSupportItemPickRate = 0.3;

        /// <summary>
        /// Pick rate a late item needs to complete a build.
        /// </summary>
        public const double MinLatePickRate = 0.03;

        /// <summary>
        /// Pick rate a keystone family needs to be drawn (the most picked one always is).
        /// </summary>
        public const double MinPagePickRate = 0.04;

        /// <summary>
        /// Rune pages kept per position.
        /// </summary>
        public const int MaxPages = 4;

        private const int BuildSize = 6;

        // Items sharing a unique passive: a build never holds two of a group. Last Whisper, Lifeline, Spellblade, Hydra,
        // Blight, Mana Charge, Annul, Quicksilver, Immolate.
        private static readonly HashSet<int>[] UniqueGroups =
        {
            new HashSet<int> { 3036, 3033, 6694 },
            new HashSet<int> { 3053, 3156, 6673 },
            new HashSet<int> { 3078, 3100, 6662, 3508 },
            new HashSet<int> { 3074, 3748, 6698 },
            new HashSet<int> { 3135, 3137 },
            new HashSet<int> { 3003, 3004, 3119, 3040, 3042, 3121 },
            new HashSet<int> { 3102, 3814 },
            new HashSet<int> { 3139, 6035 },
            new HashSet<int> { 3068, 6664 },
        };

        private static readonly Dictionary<string, string> RoleFr = new Dictionary<string, string>
        {
            ["TOP"] = "Top",
            ["JUNGLE"] = "Jungle",
            ["MID"] = "Mid",
            ["ADC"] = "ADC",
            ["SUPPORT"] = "Support",
        };

        /// <summary>
        /// The seed of a champion's build in a run. It names the run (player and run number, both known before the run
        /// is saved) and the champion, not where the champion stands: the starter card, the wheel result and the
        /// champion it becomes draw the same build, and the memorised list and OP.GG's land on the same one as long as
        /// they agree.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="championKey">Numeric champion key.</param>
        /// <returns>The seed text.</returns>
        public static string Seed(PokelolRunState run, string championKey) => $"build:{run.PlayerId}:{run.Number}:{championKey}";

        /// <summary>
        /// The builds a champion can be imposed, from what OP.GG publishes for it.
        /// </summary>
        /// <param name="positions">OP.GG's builds, one entry per position.</param>
        /// <param name="catalog">Data Dragon catalog, to keep finished items only (everything is kept when empty).</param>
        /// <returns>The positions kept, most played first; empty when nothing usable.</returns>
        public static List<PokelolPositionPool> Build(IEnumerable<OpggPositionBuilds> positions, DataDragonCatalog catalog)
        {
            var played = positions
                .Where(p => p.Games > 0)
                .OrderByDescending(p => p.Games)
                .ThenBy(p => p.Position, StringComparer.Ordinal)
                .ToList();
            var total = played.Sum(p => (double)p.Games);

            var result = new List<PokelolPositionPool>();
            foreach (var position in played)
            {
                var share = total > 0 ? position.Games / total : 0;
                if (result.Count > 0 && (share < MinPositionShare || position.Games < MinPositionGames))
                {
                    continue;
                }

                var sets = ItemSets(position, catalog);
                if (sets.Count == 0)
                {
                    continue;
                }

                result.Add(new PokelolPositionPool
                {
                    Role = RoleFr.TryGetValue(position.Position, out var fr) ? fr : position.Position,

                    // Rounded so the pool shipped in the snapshot and the one read live draw alike.
                    Share = Math.Round(share, 4),
                    ItemSets = sets,
                    Late = LateItems(position, catalog),
                    Pages = Pages(position),
                });
            }

            return result;
        }

        /// <summary>
        /// Draws the build imposed on a champion: a position weighted by the square root of its share (the main one
        /// stays the most likely, the others come up regularly), then the start of an item path within it with equal
        /// chances, completed to six by late items drawn by how often they are built (<see cref="Complete"/>). The
        /// archetype is read from those items, and the runes follow the archetype (<see cref="PageFor"/>).
        /// Deterministic: the same pool and seed always give the same build.
        /// </summary>
        /// <param name="pool">The champion's builds.</param>
        /// <param name="seed">Seed text (<see cref="Seed"/>).</param>
        /// <param name="from">Where the build comes from: opgg or snapshot.</param>
        /// <param name="catalog">Data Dragon catalog, to read the archetype of the items.</param>
        /// <returns>The build, or null when the pool is empty.</returns>
        public static PokelolKit? Draw(IReadOnlyList<PokelolPositionPool> pool, string seed, string from, DataDragonCatalog catalog)
        {
            var usable = pool.Where(p => p.ItemSets.Count > 0).ToList();
            if (usable.Count == 0)
            {
                return null;
            }

            var weights = usable.Select(p => Math.Sqrt(Math.Max(p.Share, 0))).ToList();
            var sum = weights.Sum();
            var position = usable[0];
            if (sum > 0)
            {
                var target = PokelolRandom.Hash01($"{seed}:position") * sum;
                for (var i = 0; i < usable.Count; i++)
                {
                    target -= weights[i];
                    if (target < 0)
                    {
                        position = usable[i];
                        break;
                    }
                }
            }

            var items = Complete(position, Pick(position.ItemSets, $"{seed}:items"), $"{seed}:late", catalog);
            var archetype = PokelolArchetypes.ClassifyItems(items, catalog);
            var page = PageFor(pool, archetype, catalog, seed, position);

            return new PokelolKit
            {
                Items = items.ToList(),
                Keystone = page?.Keystone,
                Page = page,
                From = from,
                Role = position.Role,
            };
        }

        /// <summary>
        /// The rune page of an archetype for a champion: drawn among the champion's pages played where it builds that
        /// archetype, keeping the keystones that suit it (<see cref="PokelolArchetypes.KeystoneFits"/>). When the
        /// champion never builds it, among all its pages that suit it, then among all its pages.
        /// </summary>
        /// <param name="pool">The champion's builds.</param>
        /// <param name="archetype">Archetype, or null when the items tell nothing.</param>
        /// <param name="catalog">Data Dragon catalog, to read the archetype of the item paths.</param>
        /// <param name="seed">Seed text (<see cref="Seed"/>).</param>
        /// <param name="position">The position the items were drawn at, whose pages come first; null for none.</param>
        /// <returns>A copy of the page, or null when the champion has none.</returns>
        public static PokelolRunePage? PageFor(IReadOnlyList<PokelolPositionPool> pool, string? archetype, DataDragonCatalog catalog, string seed, PokelolPositionPool? position = null)
        {
            var ordered = (position is null ? pool : new[] { position }.Concat(pool.Where(p => p != position))).ToList();
            var where = archetype is null
                ? (position is null ? ordered : new List<PokelolPositionPool> { position })
                : ordered.Where(p => p == position || p.ItemSets.Any(s => PokelolArchetypes.ClassifyItems(Complete(p, s, null, catalog), catalog) == archetype)).ToList();

            static List<PokelolRunePage> Distinct(IEnumerable<PokelolPositionPool> positions)
                => positions.SelectMany(p => p.Pages).GroupBy(p => p.Keystone).Select(g => g.First()).ToList();

            var candidates = Distinct(where);
            var fitting = candidates.Where(p => PokelolArchetypes.KeystoneFits(archetype, p.Keystone)).ToList();
            if (fitting.Count == 0)
            {
                fitting = Distinct(ordered).Where(p => PokelolArchetypes.KeystoneFits(archetype, p.Keystone)).ToList();
            }

            var list = fitting.Count > 0 ? fitting : candidates.Count > 0 ? candidates : Distinct(ordered);
            if (list.Count == 0)
            {
                return null;
            }

            var page = Pick(list, $"{seed}:runes");
            return new PokelolRunePage { Keystone = page.Keystone, Primary = page.Primary, Sub = page.Sub, Perks = page.Perks.ToList(), Shards = page.Shards.ToList() };
        }

        /// <summary>
        /// The build a capricious champion insists on: six items and a rune page of another archetype, both imposed
        /// like its own build. The items come from the champion's own paths of that archetype when it has some, else
        /// from another champion's (Annie turned tank plays a tank's items); the runes are the champion's pages that
        /// suit the archetype, else the page that goes with the borrowed items.
        /// Deterministic: the same pools and seed always give the same build.
        /// </summary>
        /// <param name="archetype">Archetype of the whim.</param>
        /// <param name="own">The champion's builds.</param>
        /// <param name="library">Every champion's builds, by champion key, to borrow from.</param>
        /// <param name="seed">Seed text.</param>
        /// <param name="catalog">Data Dragon catalog, to read the archetype of the item paths.</param>
        /// <returns>The build, or null when no path of that archetype exists anywhere.</returns>
        public static PokelolKit? WhimDraw(string archetype, IReadOnlyList<PokelolPositionPool> own, IReadOnlyDictionary<string, List<PokelolPositionPool>> library, string seed, DataDragonCatalog catalog)
        {
            List<(IReadOnlyList<PokelolPositionPool> Pool, PokelolPositionPool Position, List<int> Items)> PathsOf(IReadOnlyList<PokelolPositionPool> pool)
                => pool.SelectMany(p => p.ItemSets.Where(set => PokelolArchetypes.ClassifyItems(Complete(p, set, null, catalog), catalog) == archetype).Select(set => (pool, p, set))).ToList();

            var paths = PathsOf(own);
            var borrowed = paths.Count == 0;
            if (borrowed)
            {
                paths = library.OrderBy(x => x.Key, StringComparer.Ordinal).SelectMany(x => PathsOf(x.Value)).ToList();
            }

            if (paths.Count == 0)
            {
                return null;
            }

            var (pool, position, start) = Pick(paths, $"{seed}:items");

            // The late items are drawn too, as long as the build stays of the archetype insisted on.
            var items = Complete(position, start, $"{seed}:late", catalog);
            if (PokelolArchetypes.ClassifyItems(items, catalog) != archetype)
            {
                items = Complete(position, start, null, catalog);
            }

            var page = PageFor(own, archetype, catalog, seed, borrowed ? null : position);
            if (!PokelolArchetypes.KeystoneFits(archetype, page?.Keystone) || page is null)
            {
                page = PageFor(pool, archetype, catalog, seed, position) ?? page;
            }

            return new PokelolKit
            {
                Items = items.ToList(),
                Keystone = page?.Keystone,
                Page = page,
                From = "whim",
                Recorded = true,
            };
        }

        /// <summary>
        /// Completes the start of an item path to six items with the position's late items: each drawn by how often
        /// it is built, never a second pair of boots, a second support item or two items that cannot be held together.
        /// </summary>
        /// <param name="position">The position the start comes from.</param>
        /// <param name="start">Start of the path.</param>
        /// <param name="seed">Seed text; null takes the most built items first (the path players usually finish with).</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>A new list, six items at most.</returns>
        public static List<int> Complete(PokelolPositionPool position, IReadOnlyList<int> start, string? seed, DataDragonCatalog catalog)
        {
            var items = start.Take(BuildSize).ToList();
            var candidates = position.Late.Where(x => x.Id > 0 && x.Weight > 0).ToList();
            while (items.Count < BuildSize)
            {
                var open = candidates.Where(x => Fits(x.Id, items, catalog)).ToList();
                if (open.Count == 0)
                {
                    break;
                }

                var chosen = open[0];
                if (seed is not null)
                {
                    var target = PokelolRandom.Hash01($"{seed}:{items.Count}") * open.Sum(x => x.Weight);
                    foreach (var x in open)
                    {
                        target -= x.Weight;
                        chosen = x;
                        if (target < 0)
                        {
                            break;
                        }
                    }
                }

                items.Add(chosen.Id);
                candidates.Remove(chosen);
            }

            return items;
        }

        private static T Pick<T>(IReadOnlyList<T> list, string seed)
            => list[Math.Min(list.Count - 1, (int)Math.Floor(PokelolRandom.Hash01(seed) * list.Count))];

        private static bool Finished(int id, DataDragonCatalog catalog)
            => id > 0 && (catalog.Items.Count == 0 || PokelolArchetypes.IsFinishedItem(id, catalog));

        // Whether an item can join a build: not there yet, no second pair of boots or support item, nothing sharing its
        // unique passive with an item already there.
        private static bool Fits(int id, List<int> items, DataDragonCatalog catalog)
        {
            if (items.Contains(id))
            {
                return false;
            }

            bool Boots(int x) => catalog.Item(x)?.Tags.Contains("Boots") ?? false;
            if ((Boots(id) && items.Any(Boots)) || (PokelolArchetypes.IsSupportItem(id, catalog) && items.Any(x => PokelolArchetypes.IsSupportItem(x, catalog))))
            {
                return false;
            }

            return !UniqueGroups.Any(g => g.Contains(id) && items.Any(g.Contains));
        }

        // The late items a position finishes its builds with, weighted by how often they are built. The support item
        // is not one: it opens the path where it is bought.
        private static List<PokelolWeightedItem> LateItems(OpggPositionBuilds position, DataDragonCatalog catalog)
            => position.LastItems
                .Where(x => x.PickRate >= MinLatePickRate)
                .SelectMany(x => x.Ids.Select(id => (Id: id, x.PickRate)))
                .Where(x => Finished(x.Id, catalog) && !PokelolArchetypes.IsSupportItem(x.Id, catalog))
                .GroupBy(x => x.Id)
                .Select(g => new PokelolWeightedItem { Id = g.Key, Weight = Math.Round(g.Max(x => x.PickRate), 4) })
                .ToList();

        // The starts of the paths: the support item where it is bought, the core path and a pair of boots (the popular
        // pairs take turns from one path to the next). The late items complete them at the draw.
        private static List<List<int>> ItemSets(OpggPositionBuilds position, DataDragonCatalog catalog)
        {
            var boots = position.Boots
                .Where((b, i) => i == 0 || b.PickRate >= MinBootsPickRate)
                .Select(b => b.Ids.Where(id => Finished(id, catalog)).ToList())
                .Where(b => b.Count > 0)
                .ToList();

            // The support item is part of the build where it is bought (Annie support: Zaz'Zak's in four games out of
            // five), whatever the other items are; elsewhere it stays out.
            var supportItem = position.LastItems
                .Where(x => x.PickRate >= MinSupportItemPickRate)
                .SelectMany(x => x.Ids)
                .FirstOrDefault(id => Finished(id, catalog) && PokelolArchetypes.IsSupportItem(id, catalog));

            var sets = new List<List<int>>();
            var seen = new HashSet<string>();
            foreach (var core in position.Cores.Where((c, i) => i == 0 || c.PickRate >= MinCorePickRate))
            {
                var items = core.Ids.Where(id => Finished(id, catalog) && !PokelolArchetypes.IsSupportItem(id, catalog)).Distinct().ToList();
                if (items.Count == 0)
                {
                    continue;
                }

                if (supportItem > 0)
                {
                    items.Insert(0, supportItem);
                }

                var pair = boots.Count > 0 ? boots[sets.Count % boots.Count] : new List<int>();
                items.AddRange(pair.Where(id => !items.Contains(id)));
                items = items.Take(BuildSize).ToList();

                // Item order never counts in the build check, and boots alone do not make another build: the same
                // items bought in another order, or with other boots, are the same build.
                if (!seen.Add(string.Join(',', items.Where(id => !pair.Contains(id)).OrderBy(x => x))))
                {
                    continue;
                }

                sets.Add(items);
                if (sets.Count >= MaxItemSets)
                {
                    break;
                }
            }

            // No core path published: the support item and the boots, completed by the late items, still make a build.
            if (sets.Count == 0 && LateItems(position, catalog).Count > 0)
            {
                sets.Add((supportItem > 0 ? new List<int> { supportItem } : new List<int>()).Concat(boots.FirstOrDefault() ?? new List<int>()).ToList());
            }

            return sets;
        }

        // One page per keystone: the same keystone twice (two secondary trees) would only double its odds.
        private static List<PokelolRunePage> Pages(OpggPositionBuilds position)
            => position.RunePages
                .Where((p, i) => i == 0 || p.PickRate >= MinPagePickRate)
                .Where(p => p.Perks.Count > 0)
                .GroupBy(p => p.Keystone ?? p.Perks[0])
                .Select(g => g.First())
                .Take(MaxPages)
                .Select(p => new PokelolRunePage { Keystone = p.Keystone ?? p.Perks[0], Primary = p.PrimaryStyle, Sub = p.SubStyle, Perks = p.Perks.ToList(), Shards = p.Shards.ToList() })
                .ToList();
    }
}
