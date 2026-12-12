// <copyright file="PokelolBuildPoolTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using Xunit;

    /// <summary>
    /// The builds kept for a champion and the seeded draw of the one imposed.
    /// </summary>
    public class PokelolBuildPoolTests
    {
        /// <summary>
        /// Only the positions really played count: Annie mid, support and top, not ADC (2 %) nor jungle.
        /// </summary>
        [Fact]
        public void KeepsThePositionsReallyPlayed()
        {
            var pool = PokelolBuildPool.Build(PokelolTestData.AnniePositions(), PokelolTestData.Catalog);

            Assert.Equal(new[] { "Mid", "Support", "Top" }, pool.Select(p => p.Role));
        }

        /// <summary>
        /// Path starts are the core and a pair of boots, the same items in another order count once, rare paths are left
        /// out; completed, a path is six finished items.
        /// </summary>
        [Fact]
        public void KeepsSeveralFinishedItemPaths()
        {
            var mid = PokelolBuildPool.Build(new[] { PokelolTestData.AnnieMid() }, PokelolTestData.Catalog).Single();

            Assert.Equal(3, mid.ItemSets.Count);
            Assert.NotEmpty(mid.Late);
            Assert.DoesNotContain(mid.Late, x => x.Id == 1082);
            Assert.All(mid.ItemSets, start =>
            {
                Assert.Equal(4, start.Count);
                var set = PokelolBuildPool.Complete(mid, start, "seed", PokelolTestData.Catalog);
                Assert.Equal(6, set.Count);
                Assert.Equal(set.Count, set.Distinct().Count());
                Assert.All(set, id => Assert.True(PokelolArchetypes.IsFinishedItem(id, PokelolTestData.Catalog), $"{id} is not finished"));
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
            var mid = PokelolBuildPool.Build(new[] { PokelolTestData.AnnieMid() }, PokelolTestData.Catalog).Single();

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
                var run = new PokelolRunState { PlayerId = 7, Number = number };
                var seed = PokelolBuildPool.Seed(run, PokelolTestData.Annie);

                var first = PokelolBuildPool.Draw(PokelolBuildPool.Build(PokelolTestData.AnniePositions(), PokelolTestData.Catalog), seed, "opgg", PokelolTestData.Catalog);
                var again = PokelolBuildPool.Draw(PokelolBuildPool.Build(PokelolTestData.AnniePositions(), PokelolTestData.Catalog), seed, "opgg", PokelolTestData.Catalog);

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
            var created = new PokelolRunState { Id = 0, PlayerId = 7, Number = 3 };
            var saved = new PokelolRunState { Id = 42, PlayerId = 7, Number = 3 };
            var other = new PokelolRunState { Id = 43, PlayerId = 7, Number = 4 };

            Assert.Equal(PokelolBuildPool.Seed(created, "1"), PokelolBuildPool.Seed(saved, "1"));
            Assert.NotEqual(PokelolBuildPool.Seed(saved, "1"), PokelolBuildPool.Seed(other, "1"));
        }

        /// <summary>
        /// Across runs the draw covers every position and every keystone, the main position staying the most likely,
        /// and the late items vary: far more builds than path starts.
        /// </summary>
        [Fact]
        public void DrawVariesAcrossRuns()
        {
            var pool = PokelolBuildPool.Build(PokelolTestData.AnniePositions(), PokelolTestData.Catalog);
            var kits = Enumerable.Range(1, 400)
                .Select(n => PokelolBuildPool.Draw(pool, PokelolBuildPool.Seed(new PokelolRunState { PlayerId = 7, Number = n }, PokelolTestData.Annie), "opgg", PokelolTestData.Catalog))
                .OfType<PokelolKit>()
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
                Assert.Single(k.Items, id => PokelolTestData.Catalog.Item(id)?.Tags.Contains("Boots") ?? false);
            });
        }

        /// <summary>
        /// Annie drawn at support buys the support item first, then mage items: the support item is part of every
        /// path, and the build reads as Support AP, with support runes.
        /// </summary>
        [Fact]
        public void AnnieSupportBuildReadsAsSupportAp()
        {
            var pool = PokelolBuildPool.Build(new[] { PokelolTestData.AnnieSupport() }, PokelolTestData.Catalog);
            var kit = PokelolBuildPool.Draw(pool, "build:7:1:1", "opgg", PokelolTestData.Catalog);

            Assert.NotNull(kit);
            Assert.Equal("Support", kit!.Role);
            Assert.All(pool[0].ItemSets, set => Assert.Equal(3871, set[0]));
            Assert.Equal(6, kit.Items.Count);
            Assert.Equal(3871, kit.Items[0]);
            var (_, build) = PokelolEngine.BaseKitFor(kit, null, PokelolTestData.Catalog, "Support");
            Assert.Equal("Support AP", build);
            Assert.True(PokelolArchetypes.KeystoneFits("Support AP", kit.Keystone), $"keystone {kit.Keystone}");
        }

        /// <summary>
        /// The late items never put two items sharing a unique passive in one build (two Last Whisper items).
        /// </summary>
        [Fact]
        public void LateItemsRespectUniquePassives()
        {
            var position = new PokelolPositionPool
            {
                Role = "ADC",
                Share = 1,
                ItemSets = new List<List<int>> { new List<int> { 3031, 3009 } },
                Late = new List<PokelolWeightedItem>
                {
                    new PokelolWeightedItem { Id = 3036, Weight = 0.5 },
                    new PokelolWeightedItem { Id = 3033, Weight = 0.5 },
                    new PokelolWeightedItem { Id = 3094, Weight = 0.2 },
                    new PokelolWeightedItem { Id = 3020, Weight = 0.2 },
                    new PokelolWeightedItem { Id = 3089, Weight = 0.1 },
                },
            };

            for (var n = 0; n < 100; n++)
            {
                var items = PokelolBuildPool.Complete(position, position.ItemSets[0], $"seed:{n}", PokelolTestData.Catalog);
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
            var pool = new List<PokelolPositionPool>
            {
                new PokelolPositionPool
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
                var kit = PokelolBuildPool.Draw(pool, $"build:7:{n}:86", "snapshot", PokelolTestData.Catalog)!;
                Assert.Equal(6, kit.Items.Count);
                Assert.False(kit.Items.Contains(6631) && kit.Items.Contains(3074), string.Join(',', kit.Items));
                Assert.False(kit.Items.Contains(3078) && kit.Items.Contains(2510), string.Join(',', kit.Items));
            }

            Assert.Equal(new List<int> { 6631, 3031, 3009 }, PokelolBuildPool.WithoutExclusiveDuplicates(new[] { 6631, 3074, 3031, 3009, 6698 }));
        }

        /// <summary>
        /// Mid Annie never carries the support item, even if a few games end with one.
        /// </summary>
        [Fact]
        public void MidPathsLeaveTheSupportItemOut()
        {
            var mid = PokelolTestData.AnnieMid();
            mid.LastItems.Add(PokelolTestData.Pick(0.05, 3871));
            var pool = PokelolBuildPool.Build(new[] { mid }, PokelolTestData.Catalog);

            Assert.DoesNotContain(pool.SelectMany(p => p.ItemSets).SelectMany(set => set), id => id == 3871);
            Assert.DoesNotContain(pool.SelectMany(p => p.Late), x => x.Id == 3871);
        }

        /// <summary>
        /// Nothing usable gives no build.
        /// </summary>
        [Fact]
        public void EmptyPoolDrawsNothing()
        {
            Assert.Null(PokelolBuildPool.Draw(new List<PokelolPositionPool>(), "build:7:1:1", "opgg", PokelolTestData.Catalog));
            Assert.Empty(PokelolBuildPool.Build(new List<GameOn.External.OpGg.Models.OpggPositionBuilds>(), PokelolTestData.Catalog));
        }
    }
}
