// <copyright file="NuzlolBuildPoolTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Nuzlol
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using Xunit;

    /// <summary>
    /// The builds kept for a champion and the seeded draw of the one imposed.
    /// </summary>
    public class NuzlolBuildPoolTests
    {
        /// <summary>
        /// Only the positions really played count: Annie mid, support and top, not ADC (2 %) nor jungle.
        /// </summary>
        [Fact]
        public void KeepsThePositionsReallyPlayed()
        {
            var pool = NuzlolBuildPool.Build(NuzlolTestData.AnniePositions(), NuzlolTestData.Catalog);

            Assert.Equal(new[] { "Mid", "Support", "Top" }, pool.Select(p => p.Role));
        }

        /// <summary>
        /// Path starts are the core and a pair of boots, the same items in another order count once, rare paths are left
        /// out; completed, a path is six finished items.
        /// </summary>
        [Fact]
        public void KeepsSeveralFinishedItemPaths()
        {
            var mid = NuzlolBuildPool.Build(new[] { NuzlolTestData.AnnieMid() }, NuzlolTestData.Catalog).Single();

            Assert.Equal(3, mid.ItemSets.Count);
            Assert.NotEmpty(mid.Late);
            Assert.DoesNotContain(mid.Late, x => x.Id == 1082);
            Assert.All(mid.ItemSets, start =>
            {
                Assert.Equal(4, start.Count);
                var set = NuzlolBuildPool.Complete(mid, start, "seed", NuzlolTestData.Catalog);
                Assert.Equal(6, set.Count);
                Assert.Equal(set.Count, set.Distinct().Count());
                Assert.All(set, id => Assert.True(NuzlolArchetypes.IsFinishedItem(id, NuzlolTestData.Catalog), $"{id} is not finished"));
            });

            // The popular boots take turns from one path to the next.
            Assert.Contains(3020, mid.ItemSets[0]);
            Assert.Contains(3158, mid.ItemSets[1]);
        }

        /// <summary>
        /// One rune page per keystone, rare keystones left out.
        /// </summary>
        [Fact]
        public void KeepsOnePagePerKeystone()
        {
            var mid = NuzlolBuildPool.Build(new[] { NuzlolTestData.AnnieMid() }, NuzlolTestData.Catalog).Single();

            Assert.Equal(new int?[] { 8112, 8214, 8128 }, mid.Pages.Select(p => p.Keystone));
        }

        /// <summary>
        /// The same run draws the same build for a champion, however often it is asked and from a list read again: a
        /// reload or a second tab see the same draw.
        /// </summary>
        [Fact]
        public void DrawIsDeterministic()
        {
            for (var number = 1; number <= 50; number++)
            {
                var run = new NuzlolRunState { PlayerId = 7, Number = number };
                var seed = NuzlolBuildPool.Seed(run, NuzlolTestData.Annie);

                var first = NuzlolBuildPool.Draw(NuzlolBuildPool.Build(NuzlolTestData.AnniePositions(), NuzlolTestData.Catalog), seed, "opgg", NuzlolTestData.Catalog);
                var again = NuzlolBuildPool.Draw(NuzlolBuildPool.Build(NuzlolTestData.AnniePositions(), NuzlolTestData.Catalog), seed, "opgg", NuzlolTestData.Catalog);

                Assert.NotNull(first);
                Assert.NotNull(again);
                Assert.Equal(first!.Items, again!.Items);
                Assert.Equal(first.Keystone, again.Keystone);
                Assert.Equal(first.Page!.Perks, again.Page!.Perks);
                Assert.Equal(first.Role, again.Role);
            }
        }

        /// <summary>
        /// The seed names the run and the champion, not the run's database ID (unknown until the run is saved) nor
        /// where the champion stands.
        /// </summary>
        [Fact]
        public void SeedSurvivesTheRunBeingSaved()
        {
            var created = new NuzlolRunState { Id = 0, PlayerId = 7, Number = 3 };
            var saved = new NuzlolRunState { Id = 42, PlayerId = 7, Number = 3 };
            var other = new NuzlolRunState { Id = 43, PlayerId = 7, Number = 4 };

            Assert.Equal(NuzlolBuildPool.Seed(created, "1"), NuzlolBuildPool.Seed(saved, "1"));
            Assert.NotEqual(NuzlolBuildPool.Seed(saved, "1"), NuzlolBuildPool.Seed(other, "1"));
        }

        /// <summary>
        /// Across runs the draw covers every position and every keystone, the main position staying the most likely,
        /// and the late items vary: far more builds than path starts.
        /// </summary>
        [Fact]
        public void DrawVariesAcrossRuns()
        {
            var pool = NuzlolBuildPool.Build(NuzlolTestData.AnniePositions(), NuzlolTestData.Catalog);
            var kits = Enumerable.Range(1, 400)
                .Select(n => NuzlolBuildPool.Draw(pool, NuzlolBuildPool.Seed(new NuzlolRunState { PlayerId = 7, Number = n }, NuzlolTestData.Annie), "opgg", NuzlolTestData.Catalog))
                .OfType<NuzlolKit>()
                .ToList();

            var roles = kits.GroupBy(k => k.Role).ToDictionary(g => g.Key!, g => g.Count());
            Assert.Equal(new[] { "Mid", "Support", "Top" }, roles.Keys.OrderBy(x => x));
            Assert.True(roles["Mid"] > roles["Support"] && roles["Mid"] > roles["Top"], string.Join(", ", roles));
            Assert.True(roles["Support"] >= 40, $"Support drawn {roles["Support"]} times out of 400");
            Assert.Equal(3, kits.Select(k => k.Keystone).Distinct().Count());
            var builds = kits.Select(k => string.Join(',', k.Items.OrderBy(x => x))).Distinct().Count();
            var starts = pool.SelectMany(p => p.ItemSets).Count();
            Assert.True(builds > starts * 3, $"{builds} builds from {starts} path starts");
            Assert.All(kits, k =>
            {
                Assert.Equal(6, k.Items.Count);
                Assert.Single(k.Items, id => NuzlolTestData.Catalog.Item(id)?.Tags.Contains("Boots") ?? false);
            });
        }

        /// <summary>
        /// Annie drawn at support buys the support item first, then mage items: the support item is part of every
        /// path, and the build reads as Support AP, with support runes.
        /// </summary>
        [Fact]
        public void AnnieSupportBuildReadsAsSupportAp()
        {
            var pool = NuzlolBuildPool.Build(new[] { NuzlolTestData.AnnieSupport() }, NuzlolTestData.Catalog);
            var kit = NuzlolBuildPool.Draw(pool, "build:7:1:1", "opgg", NuzlolTestData.Catalog);

            Assert.NotNull(kit);
            Assert.Equal("Support", kit!.Role);
            Assert.All(pool[0].ItemSets, set => Assert.Equal(3871, set[0]));
            Assert.Equal(6, kit.Items.Count);
            Assert.Equal(3871, kit.Items[0]);
            var (_, build) = NuzlolEngine.BaseKitFor(kit, null, NuzlolTestData.Catalog, "Support");
            Assert.Equal("Support AP", build);
            Assert.True(NuzlolArchetypes.KeystoneFits("Support AP", kit.Keystone), $"keystone {kit.Keystone}");
        }

        /// <summary>
        /// The late items never put two items sharing a unique passive in one build (two Last Whisper items).
        /// </summary>
        [Fact]
        public void LateItemsRespectUniquePassives()
        {
            var position = new NuzlolPositionPool
            {
                Role = "ADC",
                Share = 1,
                ItemSets = new List<List<int>> { new List<int> { 3031, 3009 } },
                Late = new List<NuzlolWeightedItem>
                {
                    new NuzlolWeightedItem { Id = 3036, Weight = 0.5 },
                    new NuzlolWeightedItem { Id = 3033, Weight = 0.5 },
                    new NuzlolWeightedItem { Id = 3094, Weight = 0.2 },
                    new NuzlolWeightedItem { Id = 3020, Weight = 0.2 },
                    new NuzlolWeightedItem { Id = 3089, Weight = 0.1 },
                },
            };

            for (var n = 0; n < 100; n++)
            {
                var items = NuzlolBuildPool.Complete(position, position.ItemSets[0], $"seed:{n}", NuzlolTestData.Catalog);
                Assert.False(items.Contains(3036) && items.Contains(3033), string.Join(',', items));
                Assert.DoesNotContain(3020, items);
            }
        }

        /// <summary>
        /// A drawn build never holds two items the shop sells one of, even from a path that does (the snapshot was
        /// built before some groups were known): the first one stays, the build is completed from the position's
        /// other paths.
        /// </summary>
        [Fact]
        public void DrawnBuildsHoldOneItemOfAGroup()
        {
            var pool = new List<NuzlolPositionPool>
            {
                new NuzlolPositionPool
                {
                    Role = "Top",
                    Share = 1,
                    ItemSets = new List<List<int>>
                    {
                        new List<int> { 6631, 3078, 3074, 2510, 3009, 3036 },
                    },
                },
            };
            pool[0].ItemSets.Add(new List<int> { 6631, 3078, 3031, 3094, 3009, 3036 });

            for (var n = 0; n < 40; n++)
            {
                var kit = NuzlolBuildPool.Draw(pool, $"build:7:{n}:86", "snapshot", NuzlolTestData.Catalog)!;
                Assert.Equal(6, kit.Items.Count);
                Assert.False(kit.Items.Contains(6631) && kit.Items.Contains(3074), string.Join(',', kit.Items));
                Assert.False(kit.Items.Contains(3078) && kit.Items.Contains(2510), string.Join(',', kit.Items));
            }

            Assert.Equal(new List<int> { 6631, 3031, 3009 }, NuzlolBuildPool.WithoutExclusiveDuplicates(new[] { 6631, 3074, 3031, 3009, 6698 }));
        }

        /// <summary>
        /// Mid Annie never carries the support item, even if a few games end with one.
        /// </summary>
        [Fact]
        public void MidPathsLeaveTheSupportItemOut()
        {
            var mid = NuzlolTestData.AnnieMid();
            mid.LastItems.Add(NuzlolTestData.Pick(0.05, 3871));
            var pool = NuzlolBuildPool.Build(new[] { mid }, NuzlolTestData.Catalog);

            Assert.DoesNotContain(pool.SelectMany(p => p.ItemSets).SelectMany(set => set), id => id == 3871);
            Assert.DoesNotContain(pool.SelectMany(p => p.Late), x => x.Id == 3871);
        }

        /// <summary>
        /// Nothing usable gives no build.
        /// </summary>
        [Fact]
        public void EmptyPoolDrawsNothing()
        {
            Assert.Null(NuzlolBuildPool.Draw(new List<NuzlolPositionPool>(), "build:7:1:1", "opgg", NuzlolTestData.Catalog));
            Assert.Empty(NuzlolBuildPool.Build(new List<GameOn.External.OpGg.Models.OpggPositionBuilds>(), NuzlolTestData.Catalog));
        }
    }
}
