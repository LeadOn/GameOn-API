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
        /// Item paths are six finished items, the same items in another order count once, and rare paths are left out.
        /// </summary>
        [Fact]
        public void KeepsSeveralFinishedItemPaths()
        {
            var mid = PokelolBuildPool.Build(new[] { PokelolTestData.AnnieMid() }, PokelolTestData.Catalog).Single();

            Assert.Equal(3, mid.ItemSets.Count);
            Assert.All(mid.ItemSets, set =>
            {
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
        /// Across runs the draw covers every position, every keystone and every item path, the main position
        /// staying the most likely.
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
            var paths = kits.Select(k => string.Join(',', k.Items)).Distinct().Count();
            Assert.Equal(pool.SelectMany(p => p.ItemSets).Select(set => string.Join(',', set)).Distinct().Count(), paths);
        }

        /// <summary>
        /// Annie drawn at support buys the support item first, then mage items: the support item is part of every
        /// path, and the build still reads as AP (the archetype comes from the items, not the position).
        /// </summary>
        [Fact]
        public void AnnieSupportBuildReadsAsAp()
        {
            var pool = PokelolBuildPool.Build(new[] { PokelolTestData.AnnieSupport() }, PokelolTestData.Catalog);
            var kit = PokelolBuildPool.Draw(pool, "build:7:1:1", "opgg", PokelolTestData.Catalog);

            Assert.NotNull(kit);
            Assert.Equal("Support", kit!.Role);
            Assert.All(pool[0].ItemSets, set => Assert.Equal(3871, set[0]));
            Assert.Equal(6, kit.Items.Count);
            var (_, build) = PokelolEngine.BaseKitFor(kit, null, PokelolTestData.Catalog, "Support");
            Assert.Equal("AP", build);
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
