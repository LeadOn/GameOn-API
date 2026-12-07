// <copyright file="PokelolRunesTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.OpGg.Models;
    using Xunit;

    /// <summary>
    /// The items are drawn, the archetype is read from them, and the runes follow the archetype. Changing the build at
    /// level 5 keeps the archetype and the runes.
    /// </summary>
    public class PokelolRunesTests
    {
        /// <summary>
        /// A champion built both crit and AP at the same position: every draw carries a keystone of the archetype its
        /// items read as.
        /// </summary>
        [Fact]
        public void RunesFollowTheArchetypeOfTheItems()
        {
            var pool = PokelolBuildPool.Build(new[] { HybridAdc() }, PokelolTestData.Catalog);
            var archetypes = new HashSet<string?>();

            for (var number = 1; number <= 200; number++)
            {
                var kit = PokelolBuildPool.Draw(pool, PokelolBuildPool.Seed(new PokelolRunState { PlayerId = 3, Number = number }, "145"), "opgg", PokelolTestData.Catalog);
                Assert.NotNull(kit);
                var archetype = PokelolArchetypes.ClassifyItems(kit!.Items, PokelolTestData.Catalog);
                archetypes.Add(archetype);
                Assert.True(PokelolArchetypes.KeystoneFits(archetype, kit.Keystone), $"{archetype} drawn with keystone {kit.Keystone}");
                Assert.Equal(kit.Keystone, kit.Page!.Keystone);
            }

            Assert.Equal(new HashSet<string?> { "AP", "Critique" }, archetypes);
        }

        /// <summary>
        /// Annie, AP everywhere: her AP builds take the keystones of every position she builds AP at, Aery from her
        /// support games included, never a keystone of another archetype.
        /// </summary>
        [Fact]
        public void AnnieApTakesTheApKeystonesOfEveryPosition()
        {
            var pool = PokelolBuildPool.Build(PokelolTestData.AnniePositions(), PokelolTestData.Catalog);
            var keystones = Enumerable.Range(1, 300)
                .Select(n => PokelolBuildPool.Draw(pool, PokelolBuildPool.Seed(new PokelolRunState { PlayerId = 7, Number = n }, PokelolTestData.Annie), "opgg", PokelolTestData.Catalog))
                .OfType<PokelolKit>()
                .Where(k => k.Role == "Mid")
                .Select(k => k.Keystone)
                .ToHashSet();

            Assert.Equal(new HashSet<int?> { 8112, 8214, 8128 }, keystones);
        }

        /// <summary>
        /// An archetype the champion never builds still gets runes: those of its pages that suit it, else its own.
        /// </summary>
        [Fact]
        public void UnknownArchetypeFallsBackOnTheChampionsPages()
        {
            var pool = PokelolBuildPool.Build(PokelolTestData.AnniePositions(), PokelolTestData.Catalog);

            var tank = PokelolBuildPool.PageFor(pool, "Tank", PokelolTestData.Catalog, "build:7:1:1");

            Assert.NotNull(tank);
            Assert.Contains(tank!.Keystone, new int?[] { 8112, 8214, 8128 });
        }

        /// <summary>
        /// Level 5: the next game's items become the build, whatever they read as; the archetype and the runes stay.
        /// </summary>
        [Fact]
        public void BuildChangeKeepsArchetypeAndRunes()
        {
            var page = new PokelolRunePage { Keystone = 8112, Primary = 8100, Sub = 8200, Perks = new List<int> { 8112, 8126, 8140, 8105, 8226, 8233 }, Shards = new List<int> { 5008, 5008, 5001 } };
            var annie = new PokelolChampion
            {
                Uid = "c1",
                ChampionId = "Annie",
                Key = PokelolTestData.Annie,
                Name = "Annie",
                Level = 5,
                Build = "AP",
                Kit = new PokelolKit { Items = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 }, Keystone = 8112, Page = page, From = "opgg", Recorded = true },
                PendingRecord = "build",
            };
            annie.PerksUsed.Build = true;
            var run = new PokelolRunState { Id = 1, PlayerId = 7, Number = 1, Status = "active", Champions = new List<PokelolChampion> { annie }, Team = new List<string> { "c1" } };
            var game = new PokelolNormalizedGame
            {
                GameId = "EUW1_1",
                MatchId = "EUW1_1",
                EndedOn = DateTime.UtcNow,
                Duration = 1800,
                Me = new PokelolNormalizedPlayer
                {
                    ChampionKey = PokelolTestData.Annie,
                    Win = true,
                    Items = new List<int> { 3031, 3094, 3036, 3009 },
                    Perks = new PokelolRunePage { Keystone = 8008, Primary = 8000, Sub = 8100, Perks = new List<int> { 8008 } },
                },
            };

            PokelolEngine.ApplyGame(run, game, new PokelolContext { Catalog = PokelolTestData.Catalog, Now = DateTime.UtcNow });

            Assert.Null(annie.PendingRecord);
            Assert.Equal(new List<int> { 3031, 3094, 3036, 3009 }, annie.Kit.Items);
            Assert.Equal("AP", annie.Build);
            Assert.Equal(8112, annie.Kit.Keystone);
            Assert.Same(page, annie.Kit.Page);
        }

        // Kai'Sa-like: an ADC built crit or AP, with the keystones of both.
        private static OpggPositionBuilds HybridAdc() => new OpggPositionBuilds
        {
            Position = "ADC",
            Games = 50000,
            Cores = new List<OpggItemPick>
            {
                PokelolTestData.Pick(0.30, 3031, 3094, 3036),
                PokelolTestData.Pick(0.20, 3118, 4646, 4645),
            },
            Boots = new List<OpggItemPick> { PokelolTestData.Pick(0.9, 3009) },
            LastItems = new List<OpggItemPick> { PokelolTestData.Pick(0.3, 3089), PokelolTestData.Pick(0.2, 3157) },
            RunePages = new List<OpggRunePage>
            {
                PokelolTestData.Page(8008, 8000, 0.40),
                PokelolTestData.Page(8005, 8000, 0.25),
                PokelolTestData.Page(8112, 8100, 0.20),
                PokelolTestData.Page(8229, 8200, 0.10),
            },
        };
    }
}
