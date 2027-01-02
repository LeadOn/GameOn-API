// <copyright file="PokelolHealthTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;
    using Xunit;

    /// <summary>
    /// Version 6 of the rules: health points and what heals them, poison, burn and freeze, the trapped PC, the gold, one build
    /// per game, what a shiny is worth, and the weather.
    /// </summary>
    public class PokelolHealthTests
    {
        private const string Annie = PokelolTestData.Annie;
        private const string Garen = "86";
        private const string Lux = "99";
        private const string Teemo = "17";
        private const string Brand = "63";
        private const string Ashe = "22";

        private static readonly List<int> First = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 };
        private static readonly List<int> Second = new List<int> { 3118, 3089, 3157, 3158, 6653, 3152 };

        /// <summary>
        /// A death costs 2 health points, three times as much in a defeat, 4 when critical, nothing when dodged; a defeat
        /// without a death costs nothing.
        /// </summary>
        /// <param name="win">Whether the game is won.</param>
        /// <param name="deaths">Deaths.</param>
        /// <param name="critical">Chance of a critical hit.</param>
        /// <param name="dodge">Chance to dodge.</param>
        /// <param name="left">Health points left out of 50.</param>
        [Theory]
        [InlineData(true, 5, 0, 0, 40)]
        [InlineData(false, 5, 0, 0, 20)]
        [InlineData(true, 5, 100, 0, 30)]
        [InlineData(false, 2, 100, 0, 26)]
        [InlineData(false, 8, 0, 100, 50)]
        [InlineData(false, 0, 0, 0, 50)]
        public void DeathsCostHealthPoints(bool win, int deaths, int critical, int dodge, int left)
        {
            var (run, annie) = Run();
            (run.Rules.CriticalChance, run.Rules.DodgeChance) = (critical, dodge);

            var rec = Play(run, Annie, win, deaths);

            Assert.Equal(left, annie.Hp);
            Assert.Equal((50 - left, left), (rec.Wounds!.Lost, rec.Wounds.Left));
            Assert.Equal("alive", annie.Status);
            Assert.False(rec.Died);
        }

        /// <summary>
        /// A death costs five times as much in a surrender.
        /// </summary>
        [Fact]
        public void ASurrenderCostsMore()
        {
            var (run, annie) = Run();
            var game = Game(run, Annie, win: false, 3, null);
            game.Surrender = true;

            var rec = PokelolEngine.ApplyGame(run, game, Context()).Game!;

            Assert.True(rec.Surrender);
            Assert.Equal((30, 20), (rec.Wounds!.Lost, annie.Hp));
        }

        /// <summary>
        /// A defeat is half a level, whatever the game is worth: the second one raises the champion, with what the level brings,
        /// and a win in between leaves the half as it is.
        /// </summary>
        [Fact]
        public void ADefeatIsHalfALevel()
        {
            var (run, annie) = Run();
            run.NextEvent = new PokelolGameEvent { Kind = "doubleXp", Label = "Double XP" };
            var rec = Play(run, Annie, win: false);
            Assert.Equal((1, true), (annie.Level, annie.HalfLevel));
            Assert.Equal((true, 0, null), (rec.HalfLevel, rec.Xp, rec.LevelUp));

            rec = Play(run, Annie, win: true);
            Assert.Equal((2, true, false), (annie.Level, annie.HalfLevel, rec.HalfLevel));

            annie.Level = 19;
            rec = Play(run, Annie, win: false);
            Assert.Equal((20, false, 1), (annie.Level, annie.HalfLevel, run.Inventory["fullRestore"]));
            Assert.Equal((true, 1, 20), (rec.HalfLevel, rec.Xp, rec.LevelUp));
        }

        /// <summary>
        /// No half level past the last one, for a build not respected, nor on a run of older rules.
        /// </summary>
        [Fact]
        public void ADefeatDoesNotAlwaysGiveHalfALevel()
        {
            var (run, annie) = Run();
            (annie.Level, annie.HalfLevel) = (run.Rules.MaxLevel - 1, true);
            Play(run, Annie, win: true);
            Assert.Equal((run.Rules.MaxLevel, false), (annie.Level, annie.HalfLevel));
            Assert.False(Play(run, Annie, win: false).HalfLevel);
            Assert.False(annie.HalfLevel);

            var (strict, strictAnnie) = Run();
            (strict.Rules.CheckBuild, strict.Rules.BuildPenalty) = (true, "noReward");
            var game = Game(strict, Annie, win: false, 0, null);
            game.Me.Items = Second.ToList();
            var rec = PokelolEngine.ApplyGame(strict, game, Context()).Game!;
            Assert.Equal(("noReward", 0, false), (rec.BuildPenalty, rec.Gold, strictAnnie.HalfLevel));

            var (older, olderAnnie) = Run(PokelolEngine.RulesV5);
            older.Rules.DefeatKills = false;
            Play(older, Annie, win: false);
            Assert.False(olderAnnie.HalfLevel);
        }

        /// <summary>
        /// A defeat pays 25 gold, 25 more to the best of the losers, who gains a whole level too; an older run gives nothing for that.
        /// </summary>
        /// <param name="version">Rules version of the run.</param>
        /// <param name="ace">Whether the player was the best of the losers.</param>
        /// <param name="gold">What the game pays.</param>
        /// <param name="level">The level of the champion after it, which was halfway to the second.</param>
        /// <param name="half">Whether it is still halfway to the next.</param>
        [Theory]
        [InlineData(PokelolEngine.RulesV6, false, 25, 2, false)]
        [InlineData(PokelolEngine.RulesV6, true, 50, 2, true)]
        [InlineData(PokelolEngine.RulesV5, true, 25, 1, true)]
        public void ADefeatPaysALittle(int version, bool ace, int gold, int level, bool half)
        {
            var (run, annie) = Run(version);
            annie.HalfLevel = true;
            var game = Game(run, Annie, win: false, 0, null);
            game.Ace = ace;

            var rec = PokelolEngine.ApplyGame(run, game, Context()).Game!;

            Assert.Equal((gold, gold), (rec.Gold, run.Gold));
            Assert.Equal((level, half), (annie.Level, annie.HalfLevel));
        }

        /// <summary>
        /// With a teammate AFK a death costs 2 health points, as in a win: whatever the defeat, a surrender included.
        /// </summary>
        /// <param name="surrender">Whether the team gave up.</param>
        /// <param name="ace">Whether the player was the best of the losers.</param>
        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void AnAfkTeammateMakesDeathsCheaper(bool surrender, bool ace)
        {
            var (run, annie) = Run();
            var game = Game(run, Annie, win: false, 3, null);
            (game.AfkTeammate, game.Surrender, game.Ace) = (true, surrender, ace);

            var rec = PokelolEngine.ApplyGame(run, game, Context()).Game!;

            Assert.True(rec.AfkTeammate);
            Assert.Equal((1, 6, 44), (rec.Wounds!.Factor, rec.Wounds.Lost, annie.Hp));
        }

        /// <summary>
        /// A team change is used before the next game or lost; a game already launched when it came takes nothing away.
        /// </summary>
        [Fact]
        public void ATeamChangeIsNotKept()
        {
            var (run, _) = Run();
            (run.Rules.PcAccessMin, run.Rules.PcAccessMax, run.Rules.PcTrapChance) = (1, 1, 0);
            Play(run, Annie, win: true);
            Assert.Equal(1, run.TeamChanges);
            Play(run, Annie, win: true);
            Assert.Equal(1, run.TeamChanges);

            (run.Rules.PcAccessMin, run.Rules.PcAccessMax) = (50, 50);
            var launched = Game(run, Annie, win: true, 0, null);
            launched.EndedOn = DateTime.UtcNow.AddMinutes(20);
            PokelolEngine.ApplyGame(run, launched, Context());
            Assert.Equal(1, run.TeamChanges);
            Play(run, Annie, win: true);
            Assert.Equal(0, run.TeamChanges);

            var (older, _) = Run(PokelolEngine.RulesV5);
            older.TeamChanges = 2;
            Play(older, Garen, win: true);
            Assert.Equal(2, older.TeamChanges);
        }

        /// <summary>
        /// At 0 a champion is dead for good, even in a win; the revive alone brings it back, with its level, no affinity and
        /// half its health points.
        /// </summary>
        [Fact]
        public void AtZeroItDiesAndOnlyARevivalBringsItBack()
        {
            var (run, annie) = Run();
            (annie.Hp, annie.Level, annie.Affinity) = (6, 7, 2);

            Assert.True(Play(run, Annie, win: true, deaths: 4).Died);
            Assert.Equal(("dead", 0), (annie.Status, annie.Hp));
            Assert.DoesNotContain(annie.Uid, run.Team);

            run.Inventory["potion"] = 1;
            Assert.Throws<PokelolEngineException>(() => Use(run, "potion", annie));
            run.Inventory["revive"] = 1;
            Use(run, "revive", annie);
            Assert.Equal(("alive", 25, 8, 0), (annie.Status, annie.Hp, annie.Level, annie.Affinity));
        }

        /// <summary>
        /// The odds announced hold over many deaths, and one death does not follow another: about one in twenty critical, as
        /// many dodged.
        /// </summary>
        [Fact]
        public void CriticalsAndDodgesAreRare()
        {
            var (run, annie) = Run();
            (run.Rules.CriticalChance, run.Rules.DodgeChance, run.Rules.PcTrapChance) = (5, 5, 0);
            var wounds = new List<PokelolWounds>();
            for (var i = 0; i < 1000; i++)
            {
                annie.Hp = 50;
                wounds.Add(Play(run, Annie, win: true, deaths: 5).Wounds!);
            }

            Assert.InRange(wounds.Sum(w => w.Criticals), 180, 320);
            Assert.InRange(wounds.Sum(w => w.Dodges), 180, 320);
            Assert.InRange(wounds.Count(w => w.Criticals > 0), 150, 280);
        }

        /// <summary>
        /// The poison leaves one health point, whatever it should take; the burn and the deaths kill, poisoned or not.
        /// </summary>
        /// <param name="kind">The status.</param>
        /// <param name="hp">Health points before the game, which takes 6 by the status.</param>
        /// <param name="deaths">Deaths, 2 health points each.</param>
        /// <param name="left">Health points left.</param>
        [Theory]
        [InlineData("poison", 4, 0, 1)]
        [InlineData("poison", 1, 0, 1)]
        [InlineData("poison", 9, 2, 1)]
        [InlineData("poison", 20, 2, 10)]
        [InlineData("poison", 4, 2, 0)]
        [InlineData("burn", 4, 0, 0)]
        public void ThePoisonNeverKills(string kind, int hp, int deaths, int left)
        {
            var (run, annie) = Run();
            (annie.Hp, annie.Ailment) = (hp, new PokelolAilment { Kind = kind, Left = 3, From = "Teemo" });

            var rec = Play(run, Annie, win: true, deaths);

            Assert.Equal((hp - left, left), (rec.Wounds!.Lost, annie.Hp));
            Assert.Equal(left == 0 ? "dead" : "alive", annie.Status);
        }

        /// <summary>
        /// Killed by a champion that poisons or burns, it loses one more health point per five minutes in its next 3 to 5 games;
        /// the right cure ends it, the wrong one is refused.
        /// </summary>
        /// <param name="by">The killer.</param>
        /// <param name="kind">What it passes on.</param>
        /// <param name="cure">The item that cures it.</param>
        /// <param name="wrong">One that does not.</param>
        [Theory]
        [InlineData(Teemo, "poison", "antidote", "burnHeal")]
        [InlineData(Brand, "burn", "burnHeal", "antidote")]
        public void PoisonAndBurnLast(string by, string kind, string cure, string wrong)
        {
            var (run, annie) = Run();
            run.Rules.AilmentChance = 100;
            Assert.Equal(kind, Play(run, Annie, win: true, deaths: 1, by).Wounds!.Caught);
            Assert.Equal(48, annie.Hp);
            Assert.InRange(annie.Ailment!.Left, 3, 5);

            // On the bench a poison neither hurts nor passes, a burn does both; played, 30 minutes take 6.
            var (left, bench) = (annie.Ailment.Left, kind == "burn" ? 1 : 0);
            Play(run, Garen, win: true);
            Assert.Equal((48 - (6 * bench), left - bench), (annie.Hp, annie.Ailment.Left));
            Assert.Equal(6, Play(run, Annie, win: false).Wounds!.Ailment);
            Assert.Equal((42 - (6 * bench), left - bench - 1), (annie.Hp, annie.Ailment!.Left));

            (run.Inventory[cure], run.Inventory[wrong]) = (1, 1);
            Assert.Throws<PokelolEngineException>(() => Use(run, wrong, annie));
            Use(run, cure, annie);
            Assert.Null(annie.Ailment);
            Assert.Equal(0, Play(run, Annie, win: true).Wounds!.Lost);
        }

        /// <summary>
        /// A burn may kill a champion that did not play, on the PC too: the memorial names no opponent, and the game says nothing of
        /// the champion played.
        /// </summary>
        [Fact]
        public void ABurnKillsOnTheBench()
        {
            var (run, _) = Run();
            var lux = run.Champions.First(c => c.Key == Lux);
            (lux.Hp, lux.Ailment) = (4, new PokelolAilment { Kind = "burn", Left = 1, From = "Brand" });

            var rec = Play(run, Garen, win: true, deaths: 1, Teemo);

            Assert.False(rec.Died);
            Assert.Equal(("dead", 0, "hp"), (lux.Status, lux.Hp, lux.DeathCause));
            Assert.Null(lux.DeathAgainst);
            Assert.DoesNotContain(lux.Uid, run.Pc);
        }

        /// <summary>
        /// The best player of the losing team loses twice its deaths, not three times; a surrender costs as much as ever.
        /// </summary>
        /// <param name="surrender">Whether the team gave up.</param>
        /// <param name="factor">What a death is multiplied by.</param>
        [Theory]
        [InlineData(false, 2)]
        [InlineData(true, 5)]
        public void TheBestOfTheLosersLosesLess(bool surrender, int factor)
        {
            var (run, annie) = Run();
            var game = Game(run, Annie, win: false, 3, null);
            (game.Ace, game.Surrender) = (true, surrender);

            Assert.Equal(factor, PokelolEngine.ApplyGame(run, game, Context()).Game!.Wounds!.Factor);
            Assert.Equal(50 - (6 * factor), annie.Hp);
        }

        /// <summary>
        /// Each evolution gives 25 health points, 75 then 100 at most; a shiny evolves too, needs no other skin and keeps its own.
        /// </summary>
        /// <param name="shiny">Whether it is a shiny.</param>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AnEvolutionGivesHealthPoints(bool shiny)
        {
            var (run, annie) = Run();
            var ctx = Context();
            ctx.OwnedSkins = shiny ? new Dictionary<string, List<int>>() : new Dictionary<string, List<int>> { [Annie] = new List<int> { 1, 2, 3 } };
            (annie.Shiny, annie.Level, annie.Hp, annie.SkinNum) = (shiny, 5, 30, shiny ? 5 : 0);

            PokelolEngine.Evolve(run, annie.Uid, 0, ctx);
            Assert.Equal((55, 75, 1), (annie.Hp, PokelolEngine.MaxHp(run, annie), annie.EvolutionStage));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.Evolve(run, annie.Uid, 0, ctx));

            annie.Level = 10;
            PokelolEngine.Evolve(run, annie.Uid, 0, ctx);
            Assert.Equal((80, 100), (annie.Hp, PokelolEngine.MaxHp(run, annie)));
            Assert.Equal(shiny ? (5, 0) : (annie.EvolvedSkins.Last().Num, 2), (annie.SkinNum, annie.EvolvedSkins.Count));

            run.Inventory["potion"] = 1;
            Use(run, "potion", annie);
            Assert.Equal(100, annie.Hp);
        }

        /// <summary>
        /// A run of version 6 started before takes the balance of 2026-12-30 once, and its evolved champions their health points;
        /// what an admin sets afterwards stays. An older run keeps its own.
        /// </summary>
        [Fact]
        public void ARunAlreadyStartedTakesTheNewBalanceOnce()
        {
            var (run, annie) = Run();
            (annie.EvolutionStage, annie.Hp) = (1, 40);
            (run.Rules.Revision, run.Rules.MvpGold, run.Rules.MaxLevel, run.Rules.Prices["revive"]) = (6, 10, 10, 500);
            (run.Rules.LossGold, run.Rules.Prices["potion"]) = (0, 150);

            var read = PokelolJson.ReadRun(PokelolJson.Write(run));
            Assert.Equal((50, 100, 8, 750), (read.Rules.MvpGold, read.Rules.MaxLevel, read.Rules.WeatherChances["sun"], read.Rules.Prices["revive"]));
            Assert.Equal((25, 100), (read.Rules.LossGold, read.Rules.Prices["potion"]));
            Assert.Equal(new int?[] { 65, 50 }, read.Champions.Take(2).Select(c => c.Hp));

            // One that had the balance of 2026-12-30 already takes the price of a potion and the gold of a defeat alone.
            (read.Rules.Revision, read.Rules.MvpGold, read.Rules.LossGold, read.Rules.Prices["potion"]) = (8, 20, 0, 150);
            read = PokelolJson.ReadRun(PokelolJson.Write(read));
            Assert.Equal((20, 25, 100), (read.Rules.MvpGold, read.Rules.LossGold, read.Rules.Prices["potion"]));

            // And one that had them all, the PC that opens more often alone: one that waited longer opens it with its next game.
            (read.Rules.Revision, read.Rules.Prices["potion"]) = (10, 120);
            (read.Rules.PcAccessMin, read.Rules.PcAccessMax, read.Rules.PcTrapChance, read.ValidGames, read.LastPcAccess) = (10, 25, 5, 20, 0);
            read = PokelolJson.ReadRun(PokelolJson.Write(read));
            Assert.Equal((120, 7, 12, 10, 1), (read.Rules.Prices["potion"], read.Rules.PcAccessMin, read.Rules.PcAccessMax, read.Rules.PcTrapChance, PokelolEngine.PcIn(read)));

            read = PokelolJson.ReadRun(PokelolJson.Write(read));
            Assert.Equal((120, 65), (read.Rules.Prices["potion"], read.Champions[0].Hp));

            var (older, _) = Run(PokelolEngine.RulesV5);
            (older.Rules.Revision, older.Rules.MvpGold, older.Rules.LossGold, older.Rules.MaxLevel) = (5, 10, 0, 10);
            older = PokelolJson.ReadRun(PokelolJson.Write(older));
            Assert.Equal((10, 0, 10, 5), (older.Rules.MvpGold, older.Rules.LossGold, older.Rules.MaxLevel, older.Rules.Revision));
        }

        /// <summary>
        /// The MVPs belong to the champion that earned them, another one of the same name starting at 0; a run saved before they were
        /// counted reads them from its games.
        /// </summary>
        [Fact]
        public void EachChampionCountsItsOwnMvps()
        {
            var (run, annie) = Run();
            for (var i = 0; i < 3; i++)
            {
                var game = Game(run, Annie, true, 0, null);
                game.Mvp = i > 0;
                PokelolEngine.ApplyGame(run, game, Context());
            }

            Assert.Equal(2, annie.Stats.Mvps);
            Assert.All(run.Champions.Where(c => c != annie), c => Assert.Equal(0, c.Stats.Mvps ?? 0));

            annie.Stats.Mvps = null;
            var again = new PokelolChampion { Uid = "again", Key = Annie, ChampionId = annie.ChampionId, Name = annie.Name };
            run.Champions.Add(again);
            var read = PokelolJson.ReadRun(PokelolJson.Write(run));
            Assert.Equal((2, 0), (read.Champions.First(c => c.Uid == annie.Uid).Stats.Mvps, read.Champions.First(c => c.Uid == again.Uid).Stats.Mvps));
        }

        /// <summary>
        /// Levels go up to 100: from 15 every fifth one gives an item, the revive last.
        /// </summary>
        [Fact]
        public void EveryFifthLevelGivesAnItem()
        {
            var gifts = Enumerable.Range(1, 110).Select(level => (level, PokelolRuleBook.LevelGift(PokelolEngine.RulesV6, level)?.Id)).Where(x => x.Id is not null).ToList();
            Assert.Equal(Enumerable.Range(3, 18).Select(n => n * 5), gifts.Select(x => x.level));
            Assert.Equal(("potion", "revive"), (gifts[0].Id, gifts[^1].Id));
            Assert.Null(PokelolRuleBook.LevelGift(PokelolEngine.RulesV5, 20));
            Assert.Equal("Cadeau : Super Bonbon", PokelolRuleBook.LevelPerksOf(PokelolEngine.RulesV6)[30]);

            var (run, annie) = Run();
            annie.Level = 14;
            Play(run, Annie, win: true);
            Assert.Equal((15, 1), (annie.Level, run.Inventory["potion"]));
            annie.Level = 99;
            Play(run, Annie, win: true);
            Play(run, Annie, win: true);
            Assert.Equal((100, 1), (annie.Level, run.Inventory["revive"]));
        }

        /// <summary>
        /// The items of a build take the player's order as long as they are the same; a free extra slot stays in its place.
        /// </summary>
        [Fact]
        public void TheItemsTakeThePlayersOrder()
        {
            var (run, annie) = Run();
            annie.ExtraItems = new List<int> { 3089, 0, 3157 };
            PokelolEngine.OrderItems(run, annie.Uid, "kit", First.AsEnumerable().Reverse().ToList());
            PokelolEngine.OrderItems(run, annie.Uid, "extra", new List<int> { 3157, 3089 });
            Assert.Equal(First.AsEnumerable().Reverse(), annie.Kit.Items);
            Assert.Equal(new[] { 3157, 0, 3089 }, annie.ExtraItems);

            Assert.Throws<PokelolEngineException>(() => PokelolEngine.OrderItems(run, annie.Uid, "kit", First.Take(5).ToList()));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.OrderItems(run, annie.Uid, "kit", First.Take(5).Append(3089).ToList()));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.OrderItems(run, annie.Uid, "kit2", First));
        }

        /// <summary>
        /// Frozen, it misses the next game that counts, then thaws; an ice heal thaws it at once; it plays all the same when
        /// nobody else can.
        /// </summary>
        [Fact]
        public void AFrozenChampionMissesOneGame()
        {
            var (run, annie) = Run();
            run.Rules.FreezeChance = 100;
            Play(run, Annie, win: true, deaths: 1, Ashe);
            Assert.Equal("freeze", annie.Ailment!.Kind);

            var refused = Play(run, Annie, win: true);
            Assert.False(refused.Valid);
            Assert.Contains("gelé", refused.InvalidReason);
            Assert.True(Play(run, Garen, win: true).Valid);
            Assert.Null(annie.Ailment);

            Play(run, Annie, win: true, deaths: 1, Ashe);
            run.Inventory["iceHeal"] = 1;
            Use(run, "iceHeal", annie);
            Assert.True(Play(run, Annie, win: true, deaths: 1, Ashe).Valid);

            run.Team.RemoveAll(uid => uid != annie.Uid);
            Assert.True(Play(run, Annie, win: true).Valid);
        }

        /// <summary>
        /// A potion gives 30 health points back, to the PC too, never over the most.
        /// </summary>
        [Fact]
        public void APotionHeals()
        {
            var (run, annie) = Run();
            run.Gold = 300;
            PokelolEngine.BuyItem(run, "potion", null, Context());
            PokelolEngine.BuyItem(run, "potion", null, Context());
            PokelolEngine.BuyItem(run, "potion", null, Context());
            Assert.Equal(0, run.Gold);
            Assert.Throws<PokelolEngineException>(() => Use(run, "potion", annie));

            run.Team.Remove(annie.Uid);
            run.Pc.Add(annie.Uid);
            annie.Hp = 15;
            Use(run, "potion", annie);
            Assert.Equal(45, annie.Hp);
            Use(run, "potion", annie);
            Assert.Equal(50, annie.Hp);
        }

        /// <summary>
        /// A full restore, sold 250, gives 40 health points back and cures any status, even at full health; a potion cures nothing.
        /// </summary>
        /// <param name="kind">What the champion suffers from.</param>
        [Theory]
        [InlineData("poison")]
        [InlineData("burn")]
        [InlineData("freeze")]
        public void AFullRestoreHealsAndCures(string kind)
        {
            var (run, annie) = Run();
            run.Gold = 500;
            PokelolEngine.BuyItem(run, "fullRestore", null, Context());
            PokelolEngine.BuyItem(run, "fullRestore", null, Context());
            Assert.Equal(0, run.Gold);
            Assert.Throws<PokelolEngineException>(() => Use(run, "fullRestore", annie));

            run.Inventory["potion"] = 1;
            (annie.Hp, annie.Ailment) = (5, new PokelolAilment { Kind = kind, Left = 3 });
            Use(run, "potion", annie);
            Assert.Equal((35, kind), (annie.Hp, annie.Ailment?.Kind));

            annie.Hp = 5;
            Use(run, "fullRestore", annie);
            Assert.Equal((45, null), (annie.Hp, annie.Ailment));

            (annie.Hp, annie.Ailment) = (50, new PokelolAilment { Kind = kind, Left = 3 });
            Use(run, "fullRestore", annie);
            Assert.Equal((50, null), (annie.Hp, annie.Ailment));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.BuyItem(Run(PokelolEngine.RulesV5).Run, "fullRestore", null, Context()));
        }

        /// <summary>
        /// A Super Bonbon is a level, in the team as in the PC, with what the level gives; never past the maximum, nor to the dead.
        /// </summary>
        [Fact]
        public void ACandyIsALevel()
        {
            var (run, annie) = Run();
            run.Gold = 450;
            for (var i = 0; i < 3; i++)
            {
                PokelolEngine.BuyItem(run, "candy", null, Context());
            }

            Assert.Equal((0, 3), (run.Gold, run.Inventory["candy"]));
            annie.Level = 19;
            Use(run, "candy", annie);
            Assert.Equal((20, 1), (annie.Level, run.Inventory["fullRestore"]));

            var lux = run.Champions.First(c => c.Key == Lux);
            Use(run, "candy", lux);
            Assert.Equal(2, lux.Level);

            annie.Level = run.Rules.MaxLevel;
            Assert.Throws<PokelolEngineException>(() => Use(run, "candy", annie));
            lux.Status = "dead";
            Assert.Throws<PokelolEngineException>(() => Use(run, "candy", lux));
            Assert.Equal(1, run.Inventory["candy"]);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.BuyItem(Run(PokelolEngine.RulesV5).Run, "candy", null, Context()));
        }

        /// <summary>
        /// A Pokémon Center comes every 12 to 18 games, at the game announced, and heals the team, statuses included, not the PC.
        /// </summary>
        [Fact]
        public void ThePokemonCenterHealsTheTeam()
        {
            var (run, annie) = Run();
            run.Rules.PcTrapChance = 0;
            var lux = run.Champions.First(c => c.Key == Lux);
            var last = 0;
            for (var i = 0; i < 80; i++)
            {
                (annie.Hp, lux.Hp) = (10, 10);
                annie.Ailment = new PokelolAilment { Kind = "poison", Left = 3, From = "Teemo" };
                var next = PokelolEngine.CenterIn(run);
                var rec = Play(run, Garen, win: true);

                Assert.Equal(next == 1, rec.Center);
                Assert.Equal(10, lux.Hp);
                Assert.Equal(rec.Center ? 50 : 10, annie.Hp);
                Assert.Equal(rec.Center, annie.Ailment is null);
                if (rec.Center)
                {
                    Assert.InRange(rec.No - last, 12, 18);
                    last = rec.No;
                }
            }

            Assert.True(last > 0);
        }

        /// <summary>
        /// A trapped PC swaps at least one champion of the team, gives no team change, loses nobody and leaves someone the
        /// player can pick.
        /// </summary>
        [Fact]
        public void ATrappedPcSwapsTheTeam()
        {
            for (var id = 1; id <= 40; id++)
            {
                var (run, annie) = Run();
                run.Id = id;
                run.Rules.PcTrapChance = 100;
                (run.Rules.PcAccessMin, run.Rules.PcAccessMax) = (1, 1);
                run.Rules.StreakBonus = false;
                var (team, pc) = (run.Team.ToList(), run.Pc.ToList());
                var ctx = Context();
                ctx.OwnedChampions = new HashSet<string> { Annie };

                var rec = PokelolEngine.ApplyGame(run, Game(run, Annie, win: true, 0, null), ctx).Game!;

                Assert.Contains("↔", rec.PcTrap);
                Assert.Equal((0, 1), (run.TeamChanges, run.LastPcAccess));
                Assert.Equal((team.Count, pc.Count), (run.Team.Count, run.Pc.Count));
                Assert.Equal(team.Concat(pc).Order(), run.Team.Concat(run.Pc).Order());
                Assert.NotEqual(team, run.Team);
                Assert.Contains(annie.Uid, run.Team);
            }
        }

        /// <summary>
        /// The PC is seldom trapped, about once in twenty openings, and never while it is empty.
        /// </summary>
        [Fact]
        public void APcIsRarelyTrapped()
        {
            var (run, _) = Run();
            run.Rules.StreakBonus = false;
            for (var i = 0; i < 4000; i++)
            {
                Play(run, PokelolEngine.TeamChamps(run)[0].Key, win: true);
            }

            var traps = run.Games.Count(g => g.PcTrap is not null);
            Assert.InRange(100.0 * traps / (traps + run.Journal.Count(l => l.Text.StartsWith("Le PC s’ouvre", StringComparison.Ordinal))), 2, 9);

            var (empty, _) = Run();
            empty.Rules.PcTrapChance = 100;
            empty.Pc.Clear();
            Enumerable.Range(0, 30).ToList().ForEach(_ => Play(empty, Garen, win: true));
            Assert.DoesNotContain(empty.Games, g => g.PcTrap is not null);
            Assert.Contains(empty.Journal, l => l.Text.StartsWith("Le PC s’ouvre", StringComparison.Ordinal));
        }

        /// <summary>
        /// With the default rules two wins pay a potion and fifteen a revive; an admin's defaults saved before take them, and
        /// keep what else was chosen.
        /// </summary>
        [Fact]
        public void GoldIsScarce()
        {
            var rules = PokelolRuleBook.DefaultRules();
            Assert.Equal((2 * rules.WinGold, 15 * rules.WinGold), (rules.Prices["potion"], rules.Prices["revive"]));
            Assert.Equal((25, 25, 0, 250), (rules.LossGold, rules.AceGold, rules.KillGold, rules.ShinyOdds));

            var saved = PokelolRuleBook.FillNewRules(new PokelolRules { Revision = 5, LeaveChances = new List<int>(), WinGold = 100, KillGold = 10, ShinyOdds = 1000, EventChance = 40, Prices = new Dictionary<string, int> { ["revive"] = 2000 } });
            Assert.Equal((50, 0, 250, 750, 40), (saved.WinGold, saved.KillGold, saved.ShinyOdds, saved.Prices["revive"], saved.EventChance));

            saved.WinGold = 80;
            Assert.Equal(80, PokelolRuleBook.FillNewRules(saved).WinGold);
        }

        /// <summary>
        /// A new run takes every rule of version 6, even from an admin's defaults saved under the version before.
        /// </summary>
        [Fact]
        public void ANewRunTakesEveryRuleOfTheVersion()
        {
            var saved = new PokelolRules { Revision = 5, LeaveChances = new List<int>(), RestGames = 2, WinGold = 100, ShinyOdds = 1000, PcAccessMin = 8, PcAccessMax = 14 };
            var ctx = new PokelolContext { Catalog = PokelolTestData.Catalog, Now = DateTime.UtcNow };
            foreach (var rules in new[] { null, saved })
            {
                var run = PokelolEngine.CreateRun(ctx, 7, 1, "solo", rules, null, null, null);
                Assert.Equal((PokelolEngine.RulesV6, false), (run.Version, PokelolEngine.IsOutdated(run)));
                Assert.Equal((50, 2, 3, 5), (run.Rules.ChampionHp, run.Rules.DeathHp, run.Rules.DefeatHpFactor, run.Rules.SurrenderHpFactor));
                Assert.Equal((3, 50, 50, 250, 7, 12), (run.Rules.RestGames, run.Rules.WinGold, run.Rules.MvpGold, run.Rules.ShinyOdds, run.Rules.PcAccessMin, run.Rules.PcAccessMax));
                Assert.Equal((12, 18, 15, 25, 10), (run.Rules.CenterMin, run.Rules.CenterMax, run.Rules.DaycareMin, run.Rules.DaycareMax, run.Rules.PcTrapChance));
                Assert.Equal(PokelolRuleBook.Weathers.Count, run.Rules.WeatherChances.Count(x => x.Value > 0));
            }
        }

        /// <summary>
        /// Once a second build is there, a game is played with one of the two and the extra items, never the two mixed. An
        /// older run may still mix them.
        /// </summary>
        [Fact]
        public void TwoBuildsAreNeverMixed()
        {
            var (run, annie) = Run();
            run.Rules.CheckBuild = true;
            annie.Kit2 = Kit(Second);
            Assert.True(Build(run, First).Ok);
            Assert.True(Build(run, Second).Ok);

            var mixed = new List<int> { 3118, 4646, 4645, 3020, 3089, 3152 };
            Assert.Equal(new[] { 3089 }, Build(run, mixed).BadItems);
            Assert.NotNull(PokelolEngine.CheckLiveItems(run, annie, "live", 900, mixed, PokelolTestData.Catalog));

            // One of the second build's items as an extra may be played with the first.
            annie.Level = 2;
            PokelolEngine.SetExtraItem(run, annie.Uid, 0, 3089, PokelolTestData.Catalog, DateTime.UtcNow);
            Assert.True(Build(run, mixed).Ok);
            Assert.Null(PokelolEngine.CheckLiveItems(run, annie, "live", 900, mixed, PokelolTestData.Catalog));

            var (old, oldAnnie) = Run(PokelolEngine.RulesV5);
            old.Rules.CheckBuild = true;
            oldAnnie.Kit2 = Kit(Second);
            Assert.True(Build(old, mixed).Ok);
        }

        /// <summary>
        /// The second build comes at level 5, and the change of the first at level 8. Recording the second opens the extra items
        /// again, until the champion's next game.
        /// </summary>
        [Fact]
        public void TheSecondBuildReopensTheExtraItems()
        {
            var (run, annie) = Run();
            run.Rules.CheckBuild = true;
            annie.Level = 5;
            annie.ExtraItems = new List<int> { 3089, 3107 };
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.UseBuildPerk(run, annie.Uid, "build", DateTime.UtcNow));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.SetExtraItem(run, annie.Uid, 0, 2065, PokelolTestData.Catalog, DateTime.UtcNow));

            PokelolEngine.UseBuildPerk(run, annie.Uid, "second", DateTime.UtcNow);
            Build(run, Second);
            Assert.Equal(Second, annie.Kit2!.Items);
            Assert.True(annie.ExtraItemsOpen);
            PokelolEngine.SetExtraItem(run, annie.Uid, 0, 2065, PokelolTestData.Catalog, DateTime.UtcNow);
            Assert.Equal(new[] { 2065, 3107 }, annie.ExtraItems);

            Build(run, First);
            Assert.False(annie.ExtraItemsOpen);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.SetExtraItem(run, annie.Uid, 0, 3089, PokelolTestData.Catalog, DateTime.UtcNow));

            annie.Level = 8;
            PokelolEngine.UseBuildPerk(run, annie.Uid, "build", DateTime.UtcNow);
            var (old, oldAnnie) = Run(PokelolEngine.RulesV5);
            oldAnnie.Level = 5;
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.UseBuildPerk(old, oldAnnie.Uid, "second", DateTime.UtcNow));
        }

        /// <summary>
        /// A champion captured on a kill keeps its finished items only: its blank places take whatever is played, up to six, and
        /// no build found online ever fills them, even with none finished.
        /// </summary>
        [Fact]
        public void ACaptureKeepsFinishedItemsOnly()
        {
            var (run, _) = Run();
            run.Rules.CheckBuild = true;
            run.Rules.KillDropChance = 100;
            var game = Game(run, Annie, win: true, 0, null);
            game.Enemies = new List<PokelolNormalizedEnemy>
            {
                new PokelolNormalizedEnemy { ChampionKey = Teemo, KillsByMe = 1, Items = new List<int> { 3118, 1082, 3867 } },
                new PokelolNormalizedEnemy { ChampionKey = Brand, KillsByMe = 1, Items = new List<int> { 1082 } },
            };
            PokelolEngine.ApplyGame(run, game, Context());

            var teemo = run.Champions.Single(c => c.Key == Teemo);
            var brand = run.Champions.Single(c => c.Key == Brand);
            Assert.Equal(new[] { 3118 }, teemo.Kit.Items);
            Assert.Empty(brand.Kit.Items);
            PokelolEngine.EnsureKits(run, _ => Kit(First), PokelolTestData.Catalog);
            Assert.Empty(brand.Kit.Items);
            Assert.False(PokelolEngine.ProvisionalKit(brand.Kit, 0));

            var free = new List<int> { 3075, 3068 };
            Assert.True(Build(run, free, Teemo).Ok);
            Assert.Equal(new[] { 3118, 3075, 3068 }, teemo.Kit.Items);
            Assert.True(Build(run, new List<int> { 3143, 4401, 3065 }, Teemo).Ok);
            Assert.Equal(new[] { 3089 }, Build(run, new List<int> { 3118, 3089 }, Teemo).BadItems);
        }

        /// <summary>
        /// A shiny plays an imposed build and tires like any other, but wears any skin of its champion and drops twice as often
        /// on its kills; before, it was the other way round.
        /// </summary>
        [Fact]
        public void AShinyDropsMoreAndWearsAnySkin()
        {
            var (run, annie) = Run();
            var ctx = Context();
            run.Rules.CheckBuild = true;
            run.Rules.ObedienceLimit = 3;
            annie.Shiny = true;
            Assert.False(Build(run, new List<int> { 3075 }).Ok);
            Enumerable.Range(0, 3).ToList().ForEach(_ => Build(run, First));
            Assert.True(PokelolRuleBook.IsResting(annie));

            Assert.Equal(new[] { 1, 2, 3, 4, 5 }, PokelolEngine.FreeSkins(run, annie, ctx.Catalog)!.Select(s => s.Num));
            PokelolEngine.WearSkin(run, annie.Uid, 5, ctx.Catalog);
            Assert.Equal((5, "Skin 5"), (annie.SkinNum, annie.SkinName));
            PokelolEngine.WearSkin(run, annie.Uid, 0, ctx.Catalog);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.WearSkin(run, annie.Uid, 101, ctx.Catalog));

            Assert.Equal(2, PokelolRuleBook.DropFactor(run, annie, DateTime.UtcNow));
            Assert.Equal(6, PokelolRuleBook.KillDropChanceAt(run.Rules, 2, 2));

            var (old, oldAnnie) = Run(PokelolEngine.RulesV5);
            oldAnnie.Shiny = true;
            Assert.Null(PokelolEngine.FreeSkins(old, oldAnnie, ctx.Catalog));
            Assert.Equal(1, PokelolRuleBook.DropFactor(old, oldAnnie, DateTime.UtcNow));
        }

        /// <summary>
        /// An older run knows none of it: a defeat still kills, no health points, no Pokémon Center, and the new items are not for
        /// sale.
        /// </summary>
        [Fact]
        public void AnOlderRunKeepsItsRules()
        {
            var (run, annie) = Run(PokelolEngine.RulesV5);
            run.Gold = 1000;
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.BuyItem(run, "potion", null, Context()));
            Assert.Null(PokelolEngine.CenterIn(run));
            Assert.DoesNotContain(PokelolRuleBook.LootOf(run.Version), x => x.Item.Id == "potion");
            Assert.Contains(PokelolRuleBook.LootOf(PokelolEngine.RulesV6), x => x.Item.Id == "potion");

            var rec = Play(run, Annie, win: false);
            Assert.Equal("dead", annie.Status);
            Assert.Null(rec.Wounds);
        }

        /// <summary>
        /// The champions that pass something on exist under those Data Dragon IDs, and an admin cannot store impossible health.
        /// </summary>
        [Fact]
        public void AnAdminCannotStoreImpossibleHealth()
        {
            var (run, _) = Run();
            foreach (var break_ in new Action<PokelolChampion>[] { c => c.Hp = 0, c => c.Hp = 51, c => c.Ailment = new PokelolAilment { Kind = "sleep", Left = 1 } })
            {
                var edited = PokelolJson.ReadRun(PokelolJson.Write(run));
                break_(edited.Champions[0]);
                Assert.Throws<PokelolEngineException>(() => PokelolAdminEdits.Settle(run, edited, null, DateTime.UtcNow));
            }

            Assert.Equal("poison", PokelolRuleBook.Ailing["Teemo"]);
        }

        /// <summary>
        /// With the default rules the sun, the rain or the fog is never more than four games away, over a capture as over any game,
        /// and the sky is clear less than half of the time; a weather lasts 1 to 3 games, as announced, the blizzard the rarest.
        /// </summary>
        [Fact]
        public void TheWeatherChangesOften()
        {
            var (run, annie) = Run();
            run.Rules.PcTrapChance = 0;
            run.Rules.PlacementGames = 5000;
            run.Rules.WeatherChances = new PokelolRules().WeatherChances;
            var played = new List<string?>();
            var lengths = new SortedSet<int>();
            var (since, longest) = (0, 0);
            for (var i = 0; i < 2000; i++)
            {
                (annie.Hp, annie.Ailment) = (50, null);
                var before = run.Weather is { } sky ? (sky.Kind, sky.Left) : default;
                var rec = Play(run, Annie, win: true);
                played.Add(rec.Weather);
                Assert.Equal(before.Kind, rec.Weather);
                if (before.Left > 1)
                {
                    Assert.Equal((before.Kind, before.Left - 1), (run.Weather!.Kind, run.Weather.Left));
                }
                else if (run.Weather is not null)
                {
                    lengths.Add(run.Weather.Left);
                }

                since = rec.Weather is "sun" or "rain" or "fog" ? 0 : since + 1;
                longest = Math.Max(longest, since);
            }

            int Games(string? kind) => played.Count(k => k == kind);
            Assert.Equal(4, longest);
            Assert.InRange(Games(null), 500, 900);
            Assert.Equal(new[] { 1, 2, 3 }, lengths);
            Assert.All(run.Rules.WeatherChances.Keys, kind => Assert.True(Games(kind) >= Games("blizzard") && Games("blizzard") > 0));

            var (older, _) = Run(PokelolEngine.RulesV5);
            older.Rules.WeatherChances = new Dictionary<string, int> { ["sun"] = 100 };
            Play(older, Garen, win: true);
            Assert.Null(older.Weather);
        }

        /// <summary>
        /// A game launched before the weather was announced is played under it all the same, or a player who chains games would
        /// never see it change; the fog alone asks nothing of it.
        /// </summary>
        [Fact]
        public void TheWeatherTakesAGameAlreadyLaunched()
        {
            var (run, annie) = Run();
            run.Weather = new PokelolWeather { Kind = "fog", Left = 1, On = DateTime.UtcNow };
            var launched = Game(run, Annie, win: true, 0, null);
            launched.EndedOn = DateTime.UtcNow.AddMinutes(20);
            run.LiveSkins = new PokelolLiveSkins { GameId = launched.GameId, Autofill = false };

            var rec = PokelolEngine.ApplyGame(run, launched, Context()).Game!;

            Assert.Equal(("fog", (bool?)null), (rec.Weather, rec.Autofill));
            Assert.Equal((50, 2), (rec.Gold, annie.Level));
            Assert.Null(run.Weather);
        }

        /// <summary>
        /// Under the fog, only a game the client is sure was not played in autofill loses its rewards; it still counts, and the
        /// fog lifts after that one game whatever happened.
        /// </summary>
        /// <param name="autofill">What the client told; null when it could not.</param>
        /// <param name="rewarded">Whether the game pays.</param>
        [Theory]
        [InlineData(true, true)]
        [InlineData(null, true)]
        [InlineData(false, false)]
        public void TheFogAsksForAnAutofill(bool? autofill, bool rewarded)
        {
            var (run, annie) = Run();
            run.Weather = new PokelolWeather { Kind = "fog", Left = 1 };
            var game = Game(run, Annie, win: true, 2, null);
            run.LiveSkins = new PokelolLiveSkins { GameId = game.GameId, Autofill = autofill };

            var rec = PokelolEngine.ApplyGame(run, game, Context()).Game!;

            Assert.True(rec.Valid);
            Assert.Equal((autofill, "fog"), (rec.Autofill, rec.Weather));
            Assert.Equal(rewarded ? (50, 2) : (0, 1), (run.Gold, annie.Level));
            Assert.Equal(4, rec.Wounds!.Lost + (rec.Wounds.Dodges * 2));
            Assert.Null(run.Weather);

            // What was told of another game says nothing of this one.
            run.Weather = new PokelolWeather { Kind = "fog", Left = 1 };
            run.LiveSkins = new PokelolLiveSkins { GameId = "other", Autofill = false };
            Assert.Null(Play(run, Annie, win: true).Autofill);
        }

        /// <summary>
        /// The storm makes criticals three times as likely and the fog dodges twice; the blizzard takes a health point every
        /// five minutes, defeat or not; the snow freezes whoever the killer is.
        /// </summary>
        [Fact]
        public void TheWeatherWeighsOnTheDeaths()
        {
            var (run, annie) = Run();
            run.Rules.PcTrapChance = 0;
            PokelolWounds Under(string kind, int deaths, bool win = true)
            {
                (annie.Hp, annie.Ailment, run.Weather) = (50, null, new PokelolWeather { Kind = kind, Left = 1 });
                return Play(run, Annie, win, deaths).Wounds!;
            }

            Assert.InRange(Enumerable.Range(0, 500).Sum(_ => Under("storm", 4).Criticals), 240, 360);
            Assert.InRange(Enumerable.Range(0, 500).Sum(_ => Under("fog", 4).Dodges), 150, 250);
            Assert.InRange(Enumerable.Range(0, 500).Count(_ => Under("snow", 1).Caught == "freeze"), 12, 40);
            var cold = Under("blizzard", 1, win: false);
            Assert.Equal((6, 12), (cold.Blizzard, cold.Lost));
        }

        /// <summary>
        /// The rain puts out the burns of the team and the sun thaws it, not the PC, before each game under them; nobody
        /// catches in these games what they cure, and all the rest once the sky has changed.
        /// </summary>
        /// <param name="sky">The weather.</param>
        /// <param name="kind">What it cures.</param>
        /// <param name="by">A champion who passes it on.</param>
        [Theory]
        [InlineData("rain", "burn", Brand)]
        [InlineData("sun", "freeze", Ashe)]
        public void RainAndSunCure(string sky, string kind, string by)
        {
            var (run, annie) = Run();
            (run.Rules.AilmentChance, run.Rules.FreezeChance) = (100, 100);
            run.Rules.WeatherChances = new Dictionary<string, int> { [sky] = 100 };
            var lux = run.Champions.First(c => c.Key == Lux);
            annie.Ailment = new PokelolAilment { Kind = kind, Left = 3, From = "?" };
            lux.Ailment = new PokelolAilment { Kind = kind, Left = 3, From = "?" };

            Play(run, Garen, win: true);

            Assert.Equal(sky, run.Weather!.Kind);
            run.Weather.Left = 2;
            Assert.Null(annie.Ailment);
            Assert.NotNull(lux.Ailment);
            run.Rules.WeatherChances.Clear();
            Assert.Null(Play(run, Annie, win: true, deaths: 3, by).Wounds!.Caught);
            Assert.Null(Play(run, Annie, win: true, deaths: 3, by).Wounds!.Caught);
            Assert.Null(run.Weather);
            Assert.Equal(kind, Play(run, Annie, win: true, deaths: 3, by).Wounds!.Caught);
        }

        /// <summary>
        /// Each weather keeps away what goes against it, and nothing else: no frost in the sun, no fire in the rain nor the snow.
        /// </summary>
        /// <param name="sky">The weather.</param>
        /// <param name="by">A champion who passes a status on.</param>
        /// <param name="caught">What its deaths give under this weather.</param>
        [Theory]
        [InlineData("sun", Ashe, null)]
        [InlineData("sun", Brand, "burn")]
        [InlineData("rain", Brand, null)]
        [InlineData("rain", Ashe, "freeze")]
        [InlineData("snow", Brand, null)]
        [InlineData("blizzard", Brand, "burn")]
        [InlineData("storm", Brand, "burn")]
        public void AWeatherKeepsItsOppositeAway(string sky, string by, string? caught)
        {
            var (run, _) = Run();
            (run.Rules.AilmentChance, run.Rules.FreezeChance) = (100, 100);
            run.Weather = new PokelolWeather { Kind = sky, Left = 1 };
            var seen = Play(run, Annie, win: true, deaths: 1, by).Wounds!.Caught;
            Assert.True(seen == caught || (sky == "snow" && seen == "freeze"));
        }

        /// <summary>
        /// A weather set by hand is one the engine knows.
        /// </summary>
        [Fact]
        public void AnAdminCannotStoreAnUnknownWeather()
        {
            var (run, _) = Run();
            foreach (var sky in new[] { new PokelolWeather { Kind = "hail", Left = 1 }, new PokelolWeather { Kind = "sun", Left = 0 } })
            {
                var edited = PokelolJson.ReadRun(PokelolJson.Write(run));
                edited.Weather = sky;
                Assert.Throws<PokelolEngineException>(() => PokelolAdminEdits.Settle(run, edited, null, DateTime.UtcNow));
            }
        }

        /// <summary>
        /// Nobody of the team can be picked, one banned and the others not owned: the game played with another champion counts and
        /// brings everything but levels, won or lost, and costs nobody health points.
        /// </summary>
        /// <param name="win">Whether the game is won.</param>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void AGameOffTheTeamCountsWhenNobodyCouldBePicked(bool win)
        {
            var (run, annie) = Run();
            run.NextEvent = new PokelolGameEvent { Kind = "objective", Type = "deathless", Label = "Sans mourir", Reward = "loot" };
            var (ctx, game) = OffTeam(run, win, banned: Annie);
            (game.Mvp, game.Ace, game.LpPending) = (win, !win, true);

            var rec = PokelolEngine.ApplyGame(run, game, ctx).Game!;

            Assert.True(rec.Valid);
            Assert.Null(rec.Uid);
            Assert.Equal("Annie (banni), Garen (non possédé), Ahri (non possédé)", rec.OffTeam);
            Assert.Equal((1, win ? 1 : 0, win ? 100 : 50), (run.ValidGames, run.Streak, rec.Gold));
            Assert.Equal((0, null, false), (rec.Xp, rec.LevelUp, rec.HalfLevel));
            Assert.All(run.Champions, c => Assert.Equal((1, false, 50, 0), (c.Level, c.HalfLevel, c.Hp, c.Stats.Games)));
            Assert.False(rec.Died);
            Assert.Equal(annie.Uid, run.Team[0]);

            PokelolEngine.SettleLp(run, rec, win ? 20 : -20, null, DateTime.UtcNow);
            Assert.Equal(win ? 20 : 0, run.Rounds.Progress);
        }

        /// <summary>
        /// Off the team, a game does not count while someone of the team could be picked, while nothing says otherwise (bans or owned
        /// champions unknown), with nobody left alive in the team, or on a run of older rules.
        /// </summary>
        [Fact]
        public void AGameOffTheTeamDoesNotCountByChoice()
        {
            bool Counts(Action<PokelolRunState, PokelolContext, PokelolNormalizedGame> change, int version = PokelolEngine.RulesV6)
            {
                var (run, _) = Run(version);
                var (ctx, game) = OffTeam(run, true, banned: Annie);
                change(run, ctx, game);
                var rec = PokelolEngine.ApplyGame(run, game, ctx).Game!;
                Assert.Equal(rec.Valid, rec.OffTeam is not null);
                return rec.Valid;
            }

            Assert.True(Counts((_, _, _) => { }));
            Assert.True(Counts((_, _, game) => (game.EnemyBans, game.Taken) = (new HashSet<string>(), new HashSet<string> { Annie })));
            Assert.False(Counts((_, _, game) => game.EnemyBans.Clear()));
            Assert.False(Counts((_, ctx, _) => ctx.OwnedChampions = null));
            Assert.False(Counts((run, _, _) => run.Team.Clear()));
            Assert.False(Counts((_, _, _) => { }, PokelolEngine.RulesV5));
        }

        /// <summary>
        /// A ban of the player's own never excuses a game off the team. Riot only gives the side of a ban: without the desktop app to
        /// say which one was the player's, a ban of their side excuses nothing either.
        /// </summary>
        /// <param name="ownBan">The champion the app saw the player ban.</param>
        /// <param name="counts">Whether the game counts.</param>
        /// <param name="reason">Why it does not.</param>
        [Theory]
        [InlineData(Annie, false, "Teemo n’est pas dans l’équipe (tu as banni Annie toi-même)")]
        [InlineData(Lux, true, null)]
        [InlineData(null, false, "Teemo n’est pas dans l’équipe (ton équipe a banni Annie : sans l’app à jour, impossible de savoir si c’est toi)")]
        public void TheOwnBanExcusesNothing(string? ownBan, bool counts, string? reason)
        {
            var (run, _) = Run();
            var (ctx, game) = OffTeam(run, false, banned: Lux);
            game.TeamBans.Add(Annie);
            run.LiveSkins = new PokelolLiveSkins { GameId = game.GameId, OwnBan = ownBan };

            var rec = PokelolEngine.ApplyGame(run, game, ctx).Game!;

            Assert.Equal((counts, reason), (rec.Valid, rec.InvalidReason));
            Assert.Equal(counts ? 1 : 0, run.ValidGames);
        }

        /// <summary>
        /// Banning one's own healthy champion does not free the one resting.
        /// </summary>
        [Fact]
        public void TheOwnBanFreesNobody()
        {
            var (run, _) = Run();
            var (ctx, game) = OffTeam(run, true, banned: Lux);
            ctx.OwnedChampions!.Add(Garen);
            run.Champions[1].RestLeft = 2;
            game.Me.ChampionKey = Garen;
            game.TeamBans.Add(Annie);
            run.LiveSkins = new PokelolLiveSkins { GameId = game.GameId, OwnBan = Annie };

            Assert.False(PokelolEngine.ApplyGame(run, game, ctx).Game!.Valid);
        }

        /// <summary>
        /// The only teammate fit to play is banned: the one resting may play, and nobody has to play it.
        /// </summary>
        /// <param name="key">Champion played.</param>
        /// <param name="uid">The run's champion the game goes to.</param>
        [Theory]
        [InlineData(Garen, "c2")]
        [InlineData(Teemo, null)]
        public void ABanFreesTheChampionResting(string key, string? uid)
        {
            var (run, _) = Run();
            var (ctx, game) = OffTeam(run, true, banned: Annie);
            ctx.OwnedChampions!.Add(Garen);
            run.Champions[1].RestLeft = 2;
            game.Me.ChampionKey = key;

            var rec = PokelolEngine.ApplyGame(run, game, ctx).Game!;

            Assert.Equal((true, uid), (rec.Valid, rec.Uid));
        }

        // A game with Teemo, who is not in the run, by a player who owns Annie alone of the team.
        private static (PokelolContext Context, PokelolNormalizedGame Game) OffTeam(PokelolRunState run, bool win, string banned)
        {
            var (ctx, game) = (Context(), Game(run, Teemo, win, 3, null));
            ctx.OwnedChampions = new HashSet<string> { Annie };
            game.EnemyBans.Add(banned);
            return (ctx, game);
        }

        private static PokelolBuildCheck Build(PokelolRunState run, List<int> items, string key = Annie)
        {
            var game = Game(run, key, win: true, 0, null);
            game.Me.Items = items.ToList();
            var rec = PokelolEngine.ApplyGame(run, game, Context()).Game!;
            return rec.BuildCheck ?? new PokelolBuildCheck { Ok = true };
        }

        private static PokelolGameRecord Play(PokelolRunState run, string key, bool win, int deaths = 0, string? by = null)
            => PokelolEngine.ApplyGame(run, Game(run, key, win, deaths, by), Context()).Game!;

        private static void Use(PokelolRunState run, string item, PokelolChampion c) => PokelolEngine.UseItem(run, item, c.Uid, DateTime.UtcNow);

        private static PokelolKit Kit(List<int> items) => new PokelolKit { Items = items.ToList(), From = "opgg", Recorded = true };

        private static PokelolNormalizedGame Game(PokelolRunState run, string key, bool win, int deaths, string? by) => new PokelolNormalizedGame
        {
            GameId = $"{7000000000 + run.Games.Count}",
            MatchId = $"EUW1_{7000000000 + run.Games.Count}",
            QueueId = 420,
            EndedOn = DateTime.UtcNow.AddHours(1),
            Duration = 1800,
            Me = new PokelolNormalizedPlayer { ChampionKey = key, Win = win, Deaths = deaths },
            Enemies = by is null ? new List<PokelolNormalizedEnemy>() : new List<PokelolNormalizedEnemy> { new PokelolNormalizedEnemy { ChampionKey = by, KilledMe = deaths } },
        };

        // Annie, Garen and Ahri in the team, Lux and Zed on the PC; no capture game, event, theft, rest nor luck unless a test asks.
        private static (PokelolRunState Run, PokelolChampion Annie) Run(int version = PokelolEngine.RulesV6)
        {
            var rules = PokelolRuleBook.DefaultRules();
            rules.PlacementGames = 0;
            rules.CheckBuild = false;
            (rules.LeaveAfter, rules.ObedienceLimit) = (0, 0);
            rules.LeaveChances = new List<int>();
            (rules.EventChance, rules.RocketChance, rules.CriticalChance, rules.DodgeChance, rules.AilmentChance, rules.FreezeChance) = (0, 0, 0, 0, 0, 0);
            rules.PcTrapChance = version >= PokelolEngine.RulesV6 ? 5 : 0;
            rules.WeatherChances = new Dictionary<string, int>();
            var champions = new[] { (Annie, "Annie"), (Garen, "Garen"), ("103", "Ahri"), (Lux, "Lux"), ("238", "Zed") }
                .Select((c, i) => new PokelolChampion
                {
                    Uid = $"c{i + 1}",
                    Key = c.Item1,
                    ChampionId = c.Item2,
                    Name = c.Item2,
                    Build = "AP",
                    Kit = Kit(First),
                    Hp = version >= PokelolEngine.RulesV6 ? rules.ChampionHp : null,
                }).ToList();
            var run = new PokelolRunState
            {
                Id = 1,
                PlayerId = 7,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Rules = rules,
                Version = version,
                Seq = 5,
                Upgrades = new List<string> { "pc-free" },
                Champions = champions,
                Team = champions.Take(3).Select(c => c.Uid).ToList(),
                Pc = champions.Skip(3).Select(c => c.Uid).ToList(),
            };
            return (run, champions[0]);
        }

        private static PokelolContext Context() => new PokelolContext
        {
            Catalog = new DataDragonCatalog
            {
                Version = "test",
                Items = PokelolTestData.Catalog.Items,
                Champions = new[] { ("Annie", Annie), ("Garen", Garen), ("Lux", Lux), ("Teemo", Teemo), ("Brand", Brand), ("Ashe", Ashe) }.Select(c => new DataDragonChampion
                {
                    Id = c.Item1,
                    Key = c.Item2,
                    Name = c.Item1,
                    Skins = Enumerable.Range(0, 6).Select(n => new DataDragonSkin { Num = n, Name = $"Skin {n}" }).Append(new DataDragonSkin { Num = 101, Name = "Chroma", Parent = 5 }).ToList(),
                }).ToList(),
            },
            Now = DateTime.UtcNow,
            Rng = new Random(3),
        };
    }
}
