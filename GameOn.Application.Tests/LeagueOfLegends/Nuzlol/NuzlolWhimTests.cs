// <copyright file="NuzlolWhimTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Nuzlol
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using Xunit;

    /// <summary>
    /// A capricious champion insists on another archetype, and on a whole build of it: items and runes, imposed like
    /// its own build.
    /// </summary>
    public class NuzlolWhimTests
    {
        private const string Tank = "57";

        private static readonly List<int> TankItems = new List<int> { 3068, 3075, 3143, 4401, 3065, 3009 };

        /// <summary>
        /// Annie never builds tank: she borrows a tank's items, and the runes that go with them since none of her
        /// pages suits a tank.
        /// </summary>
        [Fact]
        public void WhimBorrowsItemsAndRunesOfAnotherChampion()
        {
            var annie = NuzlolBuildPool.Build(NuzlolTestData.AnniePositions(), NuzlolTestData.Catalog);

            var kit = NuzlolBuildPool.WhimDraw("Tank", annie, Library(), "whim:1", NuzlolTestData.Catalog);

            Assert.NotNull(kit);
            Assert.Equal(TankItems, kit!.Items);
            Assert.Equal(8437, kit.Keystone);
            Assert.Equal("whim", kit.From);
        }

        /// <summary>
        /// An archetype the champion builds is taken from its own paths and pages.
        /// </summary>
        [Fact]
        public void WhimOfAnOwnArchetypeKeepsTheChampionsBuilds()
        {
            var annie = NuzlolBuildPool.Build(NuzlolTestData.AnniePositions(), NuzlolTestData.Catalog);

            var kit = NuzlolBuildPool.WhimDraw("AP", annie, Library(), "whim:1", NuzlolTestData.Catalog);

            Assert.NotNull(kit);
            Assert.Contains(annie.SelectMany(p => p.ItemSets), start => start.All(kit!.Items.Contains));
            Assert.Equal(6, kit!.Items.Count);
            Assert.True(NuzlolArchetypes.KeystoneFits("AP", kit!.Keystone));
        }

        /// <summary>
        /// No path of the archetype anywhere: no build, the archetype alone is checked.
        /// </summary>
        [Fact]
        public void WhimWithoutAnyPathGivesNoBuild()
        {
            var annie = NuzlolBuildPool.Build(NuzlolTestData.AnniePositions(), NuzlolTestData.Catalog);

            Assert.Null(NuzlolBuildPool.WhimDraw("Létalité", annie, Library(), "whim:1", NuzlolTestData.Catalog));
        }

        /// <summary>
        /// Annie turned tank and played AP: the items outside the whim's build are reported, the game earns nothing.
        /// </summary>
        [Fact]
        public void WhimRejectsTheChampionsOwnBuild()
        {
            var (run, annie) = CapriciousAnnie();

            var rec = Play(run, new List<int> { 3118, 4646, 3020 }, 8112);

            Assert.False(rec.BuildCheck!.Ok);
            Assert.Equal("Tank", rec.Whim);
            Assert.Equal(new List<int> { 3118, 4646, 3020 }, rec.BuildCheck.BadItems);
            Assert.Equal(8112, rec.BuildCheck.BadKeystone);
            Assert.Equal("noReward", rec.BuildPenalty);
            Assert.Null(annie.Whim);
            Assert.Null(annie.WhimKit);
        }

        /// <summary>
        /// Part of the whim's build with its keystone respects it: a short game leaves no time to finish it.
        /// </summary>
        [Fact]
        public void WhimAcceptsPartOfItsBuild()
        {
            var (run, _) = CapriciousAnnie();

            var rec = Play(run, new List<int> { 3068, 3009 }, 8437);

            Assert.True(rec.BuildCheck!.Ok);
            Assert.Empty(rec.BuildCheck.BadItems);
        }

        /// <summary>
        /// The tank items with another keystone break the whim.
        /// </summary>
        [Fact]
        public void WhimChecksTheKeystone()
        {
            var (run, _) = CapriciousAnnie();

            var rec = Play(run, new List<int> { 3068, 3075, 3009 }, 8112);

            Assert.False(rec.BuildCheck!.Ok);
            Assert.Empty(rec.BuildCheck.BadItems);
            Assert.Equal(8112, rec.BuildCheck.BadKeystone);
        }

        /// <summary>
        /// The whim drawn when the affinity reaches its limit comes with its build, through the context.
        /// </summary>
        [Fact]
        public void WhimIsDrawnWithItsBuild()
        {
            var (run, annie) = CapriciousAnnie();
            annie.Affinity = run.Rules.ObedienceLimit - 1;
            annie.Whim = null;
            annie.WhimKit = null;
            var ctx = Context();

            Play(run, new List<int> { 3118, 4646, 3020 }, 8112, ctx);

            Assert.NotNull(annie.Whim);
            Assert.NotEqual("AP", annie.Whim);
            Assert.Equal("AP", annie.Build);
            if (annie.Whim == "Tank")
            {
                Assert.Equal(TankItems, annie.WhimKit!.Items);
            }
        }

        private static Dictionary<string, List<NuzlolPositionPool>> Library() => new Dictionary<string, List<NuzlolPositionPool>>
        {
            [Tank] = new List<NuzlolPositionPool>
            {
                new NuzlolPositionPool
                {
                    Role = "Top",
                    Share = 1,
                    ItemSets = new List<List<int>> { TankItems.ToList() },
                    Pages = new List<NuzlolRunePage>
                    {
                        new NuzlolRunePage { Keystone = 8437, Primary = 8400, Sub = 8300, Perks = new List<int> { 8437 } },
                    },
                },
            },
        };

        private static NuzlolContext Context()
        {
            var annie = NuzlolBuildPool.Build(NuzlolTestData.AnniePositions(), NuzlolTestData.Catalog);
            return new NuzlolContext
            {
                Catalog = NuzlolTestData.Catalog,
                Now = DateTime.UtcNow,
                WhimKits = (run, champion, archetype, seed) => NuzlolBuildPool.WhimDraw(archetype, annie, Library(), seed, NuzlolTestData.Catalog),
            };
        }

        private static (NuzlolRunState Run, NuzlolChampion Annie) CapriciousAnnie()
        {
            var rules = new NuzlolRules();
            var annie = new NuzlolChampion
            {
                Uid = "c1",
                ChampionId = "Annie",
                Key = NuzlolTestData.Annie,
                Name = "Annie",
                Level = 3,
                Build = "AP",
                Affinity = rules.ObedienceLimit,
                Whim = "Tank",
                WhimKit = new NuzlolKit { Items = TankItems.ToList(), Keystone = 8437, From = "whim", Recorded = true },
                Kit = new NuzlolKit { Items = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 }, Keystone = 8112, From = "opgg", Recorded = true },
            };
            var run = new NuzlolRunState { Id = 1, PlayerId = 7, Number = 1, Status = "active", Rules = rules, Champions = new List<NuzlolChampion> { annie }, Team = new List<string> { "c1" } };
            return (run, annie);
        }

        private static NuzlolGameRecord Play(NuzlolRunState run, List<int> items, int keystone, NuzlolContext? ctx = null)
        {
            var game = new NuzlolNormalizedGame
            {
                GameId = $"EUW1_{run.Games.Count + 1}",
                MatchId = $"EUW1_{run.Games.Count + 1}",
                EndedOn = DateTime.UtcNow,
                Duration = 1800,
                Me = new NuzlolNormalizedPlayer
                {
                    ChampionKey = NuzlolTestData.Annie,
                    Win = true,
                    Items = items,
                    Perks = new NuzlolRunePage { Keystone = keystone, Perks = new List<int> { keystone } },
                },
            };

            NuzlolEngine.ApplyGame(run, game, ctx ?? new NuzlolContext { Catalog = NuzlolTestData.Catalog, Now = DateTime.UtcNow });
            return run.Games.Last();
        }
    }
}
