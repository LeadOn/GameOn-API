// <copyright file="NuzlolAdventureTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.External.DataDragon.Models;
    using Xunit;

    /// <summary>
    /// Version 5 of the rules: evolutions into the skins owned, chests, the PC at random, the Poké Ball and Team Rocket.
    /// </summary>
    public class NuzlolAdventureTests
    {
        private const string Garen = "86";
        private const string Lux = "99";
        private const string Zed = "238";
        private const int Zhonya = 3157;

        private static readonly List<int> Build = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 };

        /// <summary>
        /// A new run offers its champions in their base skin, whatever the player owns; a shiny in its dearest one, never
        /// a chroma.
        /// </summary>
        /// <param name="shinyOdds">One in how many is a shiny.</param>
        /// <param name="annieSkin">Annie's skin.</param>
        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 5)]
        public void ChampionsArriveInTheirBaseSkin(int shinyOdds, int annieSkin)
        {
            var rules = NuzlolRuleBook.DefaultRules();
            rules.ShinyOdds = shinyOdds;
            var run = NuzlolEngine.CreateRun(Context(), 7, 1, "solo", rules, null, null, null);

            var annie = run.StarterOptions.First(x => x.Key == NuzlolTestData.Annie);
            Assert.Equal(annieSkin, annie.SkinNum);
            Assert.False(annie.SkinPending);
        }

        /// <summary>
        /// Level 5 turns the cheap half of the skins owned, level 10 the dear half, never the skin worn, and neither gives
        /// a second life.
        /// </summary>
        [Fact]
        public void AChampionEvolvesTwiceThroughItsOwnersSkins()
        {
            var (run, annie) = Run();
            var ctx = Context();

            annie.Level = 4;
            Assert.Null(NuzlolEngine.EvolutionOffer(run, annie, ctx));

            annie.Level = 5;
            Assert.Equal(new[] { 2, 1 }, NuzlolEngine.EvolutionOffer(run, annie, ctx)!.Skins.Select(s => s.Num));
            NuzlolEngine.Evolve(run, annie.Uid, 0, ctx);
            Assert.Contains(annie.SkinNum, new[] { 1, 2 });
            Assert.Equal(1, annie.EvolutionStage);
            Assert.True(annie.RenameOpen);
            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.Evolve(run, annie.Uid, 0, ctx));

            annie.Level = 10;
            var last = NuzlolEngine.EvolutionOffer(run, annie, ctx)!;
            Assert.Equal(2, last.Stage);
            Assert.Equal(new[] { 3, 4 }, last.Skins.Select(s => s.Num));
            NuzlolEngine.Evolve(run, annie.Uid, 0, ctx);
            Assert.Null(NuzlolEngine.EvolutionOffer(run, annie, ctx));
            Assert.Null(annie.PreEvolution);

            NuzlolEngine.ApplyGame(run, Game(run, NuzlolTestData.Annie, win: false), ctx);
            Assert.Equal("dead", annie.Status);
        }

        /// <summary>
        /// Once evolved, a champion wears its base skin or one it earned, never another one owned, and the last evolution
        /// does not give back the first one's skin.
        /// </summary>
        [Fact]
        public void AnEvolvedChampionChoosesAmongTheSkinsItEarned()
        {
            var (run, annie) = Run();
            var ctx = Context();
            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.WearSkin(run, annie.Uid, 0));

            annie.Level = 10;
            NuzlolEngine.Evolve(run, annie.Uid, 0, ctx);
            var first = annie.SkinNum;
            NuzlolEngine.WearSkin(run, annie.Uid, 0);
            Assert.Equal((0, "Skin de base"), (annie.SkinNum, annie.SkinName));
            Assert.DoesNotContain(NuzlolEngine.EvolutionOffer(run, annie, ctx)!.Skins, s => s.Num == first);

            NuzlolEngine.Evolve(run, annie.Uid, 0, ctx);
            Assert.Equal(new[] { first, annie.SkinNum }, annie.EvolvedSkins.Select(s => s.Num));
            NuzlolEngine.WearSkin(run, annie.Uid, first);
            Assert.Equal(first, annie.SkinNum);
            var other = new[] { 1, 2, 3, 4 }.First(n => annie.EvolvedSkins.All(s => s.Num != n));
            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.WearSkin(run, annie.Uid, other));
        }

        /// <summary>
        /// Without a list of skins, or without a skin of the champion, the evolution waits and says why; a shiny has none.
        /// </summary>
        [Fact]
        public void AnEvolutionWithoutASkinWaits()
        {
            var (run, annie) = Run();
            annie.Level = 5;
            var ctx = Context();
            ctx.OwnedSkins = null;
            Assert.Contains("client LoL", NuzlolEngine.EvolutionOffer(run, annie, ctx)!.Problem);

            ctx.OwnedSkins = new Dictionary<string, List<int>>();
            Assert.Contains("aucun autre skin", NuzlolEngine.EvolutionOffer(run, annie, ctx)!.Problem);
            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.Evolve(run, annie.Uid, 0, ctx));

            annie.Shiny = true;
            Assert.Null(NuzlolEngine.EvolutionOffer(run, annie, Context()));
        }

        /// <summary>
        /// A run created before keeps its own evolution: the skin chosen at level 10, and the second life.
        /// </summary>
        [Fact]
        public void AnOlderRunKeepsItsSecondLife()
        {
            var (run, annie) = Run(NuzlolEngine.RulesV4);
            var ctx = Context();
            annie.Level = 10;
            Assert.Null(NuzlolEngine.EvolutionOffer(run, annie, ctx));

            NuzlolEngine.Evolve(run, annie.Uid, 3, ctx);
            Assert.Equal(3, annie.SkinNum);
            NuzlolEngine.ApplyGame(run, Game(run, NuzlolTestData.Annie, win: false), ctx);
            Assert.Equal("alive", annie.Status);
            Assert.Equal(1, annie.Level);
        }

        /// <summary>
        /// An objective met pays a chest, won or lost, whose item goes to the bag once it is opened, once.
        /// </summary>
        [Fact]
        public void AnObjectiveMetPaysAChest()
        {
            var (run, _) = Run();
            var ctx = Context();
            run.NextEvent = Objective("kills", 8);
            var game = Game(run, Garen, win: true);
            game.Me.Kills = 8;
            NuzlolEngine.ApplyGame(run, game, ctx);

            var box = Assert.Single(run.Loot);
            Assert.Null(box.Item);
            Assert.Equal(run.Rules.WinGold + (8 * run.Rules.KillGold), run.Gold);

            NuzlolEngine.OpenLoot(run, box.Id, ctx);
            Assert.Equal(1, run.Inventory[box.Item!]);
            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.OpenLoot(run, box.Id, ctx));
        }

        /// <summary>
        /// A support is not asked for kills: its assists count twice as many.
        /// </summary>
        /// <param name="position">Position played.</param>
        /// <param name="assists">Assists.</param>
        /// <param name="met">Whether the objective is met.</param>
        [Theory]
        [InlineData("UTILITY", 16, true)]
        [InlineData("UTILITY", 15, false)]
        [InlineData("MIDDLE", 16, false)]
        public void ASupportMeetsTheKillsWithAssists(string position, int assists, bool met)
        {
            var (run, _) = Run();
            run.NextEvent = Objective("kills", 8);
            var game = Game(run, Garen, win: false);
            game.Me.Position = position;
            game.Me.Assists = assists;
            NuzlolEngine.ApplyGame(run, game, Context());

            Assert.Equal(met, run.Games.Last().Event!.Done);
        }

        /// <summary>
        /// The item an objective asks for is part of the build in its game, during it and at its end, and in no other.
        /// </summary>
        [Fact]
        public void TheObjectivesItemIsPartOfTheBuild()
        {
            var (run, annie) = Run();
            run.Rules.CheckBuild = true;
            var ctx = Context();
            var held = new List<int> { 3118, 4646, Zhonya };

            Assert.NotNull(NuzlolEngine.CheckLiveItems(run, annie, "g", 900, held, ctx.Catalog));
            run.NextEvent = Objective("item", 0, Zhonya);
            Assert.Null(NuzlolEngine.CheckLiveItems(run, annie, "g", 900, held, ctx.Catalog));

            var game = Game(run, NuzlolTestData.Annie, win: true);
            game.Me.Items = held;
            NuzlolEngine.ApplyGame(run, game, ctx);
            Assert.True(run.Games.Last().BuildCheck!.Ok);
            Assert.True(run.Games.Last().Event!.Done);
            Assert.Equal(Build, annie.Kit.Items);
            Assert.Single(run.Loot);

            run.NextEvent = null;
            game = Game(run, NuzlolTestData.Annie, win: true);
            game.Me.Items = held;
            NuzlolEngine.ApplyGame(run, game, ctx);
            Assert.False(run.Games.Last().BuildCheck!.Ok);
        }

        /// <summary>
        /// The PC opens every 8 to 14 games that count, not always at the same pace, and the page only knows the range.
        /// </summary>
        [Fact]
        public void ThePcOpensAtRandom()
        {
            var (run, _) = Run();
            run.Rules.RocketChance = 0;
            run.Rules.ObedienceLimit = 0;
            run.Rules.StreakBonus = false;
            var gaps = new List<int>();
            var last = run.LastPcAccess;
            for (var i = 0; i < 200; i++)
            {
                var range = NuzlolEngine.PcAccess(run);
                Assert.InRange(range.From, 1, range.To);
                NuzlolEngine.ApplyGame(run, Game(run, Garen, win: true), Context());
                if (run.LastPcAccess != last)
                {
                    gaps.Add(run.LastPcAccess - last);
                    last = run.LastPcAccess;
                }
            }

            Assert.All(gaps, gap => Assert.InRange(gap, 8, 14));
            Assert.True(gaps.Distinct().Count() > 2);
            Assert.Equal(gaps.Count, run.TeamChanges);
        }

        /// <summary>
        /// An armed ball captures the first champion killed that is not in the run, and stays armed until there is one.
        /// </summary>
        [Fact]
        public void ABallCapturesTheFirstKill()
        {
            var (run, _) = Run();
            run.Rules.KillDropChance = 0;
            run.Inventory["ball"] = 2;
            NuzlolEngine.UseItem(run, "ball", null, DateTime.UtcNow);
            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.UseItem(run, "ball", null, DateTime.UtcNow));
            Assert.Equal(1, run.Inventory["ball"]);

            NuzlolEngine.ApplyGame(run, Game(run, Garen, win: true), Context());
            Assert.True(run.BallArmed);

            var game = Game(run, Garen, win: true);
            game.Enemies = new List<NuzlolNormalizedEnemy>
            {
                new NuzlolNormalizedEnemy { ChampionKey = Lux, KillsByMe = 3, FirstKillAt = 600000 },
                new NuzlolNormalizedEnemy { ChampionKey = Zed, KillsByMe = 1, FirstKillAt = 200000 },
                new NuzlolNormalizedEnemy { ChampionKey = NuzlolTestData.Annie, KillsByMe = 1, FirstKillAt = 100000 },
            };
            NuzlolEngine.ApplyGame(run, game, Context());
            Assert.Equal(Zed, Assert.Single(run.Games.Last().Drops).Key);
            Assert.False(run.BallArmed);
        }

        /// <summary>
        /// The other items of the chests: a notch of tiredness, a game of neglect, the PC and a capture game.
        /// </summary>
        [Fact]
        public void TheChestItemsDoWhatTheySay()
        {
            var (run, annie) = Run();
            foreach (var (item, _) in NuzlolRuleBook.Loot)
            {
                run.Inventory[item.Id] = 1;
            }

            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.UseItem(run, "drink", annie.Uid, DateTime.UtcNow));
            annie.Affinity = 3;
            annie.RestLeft = 2;
            NuzlolEngine.UseItem(run, "drink", annie.Uid, DateTime.UtcNow);
            Assert.Equal((2, 0), (annie.Affinity, annie.RestLeft));

            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.UseItem(run, "berry", annie.Uid, DateTime.UtcNow));
            annie.Affinity = 0;
            annie.Idle = 6;
            annie.Sad = true;
            NuzlolEngine.UseItem(run, "berry", annie.Uid, DateTime.UtcNow);
            Assert.Equal((5, false), (annie.Idle, annie.Sad));

            NuzlolEngine.UseItem(run, "pcKey", null, DateTime.UtcNow);
            Assert.Equal(1, run.TeamChanges);

            Assert.False(NuzlolEngine.NextIsCapture(run));
            NuzlolEngine.UseItem(run, "lure", null, DateTime.UtcNow);
            Assert.True(NuzlolEngine.NextIsCapture(run));
            Assert.Equal("capture", run.NextEvent!.Kind);
        }

        /// <summary>
        /// Team Rocket steals one or two champions and never the last one to play; a win at once brings them back.
        /// </summary>
        [Fact]
        public void AWinRightAfterTheTheftBringsThemBack()
        {
            var run = Robbed();
            var stolen = run.Champions.Where(c => c.Status == "stolen").ToList();
            Assert.InRange(stolen.Count, 1, 2);
            Assert.All(stolen, c => Assert.Contains(c.Uid, run.Team));
            var free = run.Champions.First(c => c.Status == "alive");
            stolen[0].Affinity = 2;

            var game = Game(run, stolen[0].Key, win: true);
            NuzlolEngine.ApplyGame(run, game, Context());
            Assert.Contains("Team Rocket", run.Games.Last().InvalidReason);
            Assert.NotNull(run.Rocket);

            NuzlolEngine.ApplyGame(run, Game(run, free.Key, win: true), Context());
            Assert.Null(run.Rocket);
            Assert.Equal("rescue", run.Games.Last().Rocket);
            Assert.All(stolen, c => Assert.Equal("alive", c.Status));
            Assert.Equal(1, stolen[0].Affinity);
        }

        /// <summary>
        /// The next game lost, they come back after a few more, whatever their results; no other theft meanwhile.
        /// </summary>
        [Fact]
        public void ADefeatMakesTheTheftLast()
        {
            var run = Robbed();
            run.Rules.DefeatKills = false;
            var free = run.Champions.First(c => c.Status == "alive");
            var since = run.Rocket!.Since;
            NuzlolEngine.ApplyGame(run, Game(run, free.Key, win: false), Context());
            while (run.Rocket is not null)
            {
                Assert.Equal(since, run.Rocket.Since);
                NuzlolEngine.ApplyGame(run, Game(run, free.Key, win: true), Context());
            }

            Assert.InRange(run.ValidGames - since, 3, 6);
        }

        /// <summary>
        /// When the last champion left falls, those stolen break free: a theft never ends a run.
        /// </summary>
        [Fact]
        public void ATheftNeverEndsTheRun()
        {
            var run = Robbed();
            foreach (var c in run.Champions.Where(c => c.Status == "alive").ToList())
            {
                NuzlolEngine.ApplyGame(run, Game(run, c.Key, win: false), Context());
            }

            Assert.Equal("active", run.Status);
            Assert.Null(run.Rocket);
            Assert.Contains(run.Champions, c => c.Status == "alive");
        }

        /// <summary>
        /// Thefts are rare: with the default rules, far apart over many games, and never in an older run.
        /// </summary>
        /// <param name="version">Engine version of the run.</param>
        /// <param name="most">The most thefts expected in 300 games.</param>
        [Theory]
        [InlineData(NuzlolEngine.RulesV5, 16)]
        [InlineData(NuzlolEngine.RulesV4, 0)]
        public void TheftsAreRare(int version, int most)
        {
            var (run, _) = Run(version);
            run.Rules.ObedienceLimit = 0;
            for (var i = 0; i < 300; i++)
            {
                var free = NuzlolEngine.TeamChamps(run).First(c => c.Status == "alive");
                NuzlolEngine.ApplyGame(run, Game(run, free.Key, win: true), Context());
            }

            Assert.InRange(run.Games.Count(g => g.Rocket == "theft"), most > 0 ? 1 : 0, most);
        }

        /// <summary>
        /// An admin taking a stolen champion back ends the theft; stealing one by hand is refused.
        /// </summary>
        [Fact]
        public void AnAdminEditKeepsTheTheftWhole()
        {
            var stored = Robbed();
            var edited = Copy(stored);
            edited.Champions.ForEach(c => c.Status = "alive");
            NuzlolAdminEdits.Settle(stored, edited, null, DateTime.UtcNow);
            Assert.Null(edited.Rocket);

            var (run, _) = Run();
            var broken = Copy(run);
            broken.Champions[0].Status = "stolen";
            Assert.Throws<NuzlolEngineException>(() => NuzlolAdminEdits.Settle(run, broken, null, DateTime.UtcNow));
        }

        /// <summary>
        /// Skins sort by their price, a skin of unknown price counting as a plain one, and by age at the same price.
        /// </summary>
        [Fact]
        public void SkinsSortByValue()
        {
            var ctx = Context();
            Assert.Equal(new[] { 2, 1, 3, 4, 5 }, ctx.SkinValues.Sorted(ctx.Catalog.ChampionByKey(NuzlolTestData.Annie)!).Select(s => s.Num));
            Assert.Equal(new[] { 1, 2, 3, 4, 5 }, new NuzlolSkinValues().Sorted(ctx.Catalog.ChampionByKey(NuzlolTestData.Annie)!).Select(s => s.Num));
        }

        private static NuzlolRunState Copy(NuzlolRunState run) => NuzlolJson.ReadRun(NuzlolJson.Write(run));

        private static NuzlolGameEvent Objective(string type, double n, int? item = null)
            => new NuzlolGameEvent { Kind = "objective", Type = type, N = n, Item = item, Reward = "loot", Label = type };

        // A run Team Rocket has just attacked: it strikes for sure on the first plain game once the truce is over.
        private static NuzlolRunState Robbed()
        {
            var (run, _) = Run();
            run.Rules.EventChance = 0;
            run.Rules.RocketChance = 100;
            run.Rules.ObedienceLimit = 0;
            while (run.Rocket is null)
            {
                NuzlolEngine.ApplyGame(run, Game(run, Garen, win: true), Context());
            }

            Assert.Equal("theft", run.Games.Last().Rocket);
            return run;
        }

        private static (NuzlolRunState Run, NuzlolChampion Annie) Run(int version = NuzlolEngine.CurrentVersion)
        {
            static NuzlolChampion Champion(string uid, string key, string name) => new NuzlolChampion
            {
                Uid = uid,
                Key = key,
                ChampionId = name,
                Name = name,
                Level = 1,
                Build = "AP",
                Kit = new NuzlolKit { Items = Build.ToList(), From = "opgg", Recorded = true },
            };

            var rules = NuzlolRuleBook.DefaultRules();
            rules.PlacementGames = 0;
            rules.CheckBuild = false;
            rules.LeaveAfter = 0;
            rules.LeaveChances = new List<int>();
            var champions = new List<NuzlolChampion> { Champion("c1", NuzlolTestData.Annie, "Annie"), Champion("c2", Garen, "Garen"), Champion("c3", "22", "Ashe"), Champion("c4", "53", "Blitzcrank") };
            var run = new NuzlolRunState
            {
                Id = 1,
                PlayerId = 7,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Rules = rules,
                Version = version,
                Seq = 4,
                Upgrades = new List<string> { "pc-free" },
                Champions = champions,
                Team = champions.Select(c => c.Uid).ToList(),
            };
            return (run, champions[0]);
        }

        // Annie owns skins 1 to 4, worth 975, 520, 1350 and 1820; the fifth, the dearest, is not owned, and 101 is a chroma.
        private static NuzlolContext Context()
        {
            var skins = Enumerable.Range(0, 6).Select(n => new DataDragonSkin { Num = n, Name = $"Skin {n}" }).Append(new DataDragonSkin { Num = 101, Name = "Chroma", Parent = 5 }).ToList();
            var catalog = new DataDragonCatalog
            {
                Version = "test",
                Items = NuzlolTestData.Catalog.Items,
                Champions = new List<DataDragonChampion>
                {
                    new DataDragonChampion { Id = "Annie", Key = NuzlolTestData.Annie, Name = "Annie", Skins = skins },
                    new DataDragonChampion { Id = "Lux", Key = Lux, Name = "Lux" },
                    new DataDragonChampion { Id = "Zed", Key = Zed, Name = "Zed" },
                },
            };
            return new NuzlolContext
            {
                Catalog = catalog,
                Now = DateTime.UtcNow,
                Rng = new Random(3),
                OwnedSkins = new Dictionary<string, List<int>> { [NuzlolTestData.Annie] = new List<int> { 1, 2, 3, 4, 101 } },
                SkinValues = new NuzlolSkinValues { Values = new Dictionary<int, int> { [1001] = 975, [1002] = 520, [1003] = 1350, [1004] = 1820, [1005] = 3250 } },
            };
        }

        private static NuzlolNormalizedGame Game(NuzlolRunState run, string key, bool win) => new NuzlolNormalizedGame
        {
            GameId = $"{run.Games.Count + 1}",
            MatchId = $"EUW1_{run.Games.Count + 1}",
            QueueId = 420,
            EndedOn = DateTime.UtcNow,
            Duration = 1800,
            Me = new NuzlolNormalizedPlayer { ChampionKey = key, Win = win },
        };
    }
}
