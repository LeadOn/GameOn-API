// <copyright file="PokelolJourneyTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolPokedex;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;
    using Xunit;

    /// <summary>
    /// What a run of rules version 6 meets on its way: the weather its regions like or fear, the nemesis, the crossroads, the
    /// items held, the merchant, and what is left of the fallen: their epitaph, the flowers and the Pokédex.
    /// </summary>
    public class PokelolJourneyTests
    {
        private const string Annie = "1";
        private const string Garen = "86";
        private const string Zed = "238";

        /// <summary>
        /// A region likes a weather or fears it: the health points left of 50 after three deaths and two kills in a game.
        /// </summary>
        /// <param name="region">Region of the champion played.</param>
        /// <param name="weather">Weather.</param>
        /// <param name="win">Whether the game is won.</param>
        /// <param name="left">Health points left.</param>
        [Theory]
        [InlineData("mount-targon", "snow", true, 49)]
        [InlineData("ixtal", "rain", true, 49)]
        [InlineData("ixtal", "rain", false, 32)]
        [InlineData("void", "fog", true, 46)]
        [InlineData("freljord", "blizzard", true, 44)]
        [InlineData("demacia", "blizzard", true, 38)]
        [InlineData("ionia", "storm", true, 42)]
        [InlineData("noxus", "storm", true, 44)]
        public void TheWeatherGoesByTheRegion(string region, string weather, bool win, int left)
        {
            var (run, annie) = Run(region, weather);

            Play(run, win, deaths: 3, kills: 2, seedless: true);

            Assert.Equal(left, annie.Hp);
        }

        /// <summary>
        /// Both paths of a crossroads may be refused: the team stays on the road, and the next crossroads comes in its time.
        /// </summary>
        [Fact]
        public void ACrossroadsMayBeRefused()
        {
            var (run, _) = Run(null, null);
            run.Crossroads = new PokelolCrossroads { Paths = new List<string> { "cave", "dojo" } };

            PokelolEngine.TakePath(run, null, DateTime.UtcNow);

            Assert.Equal((null, null, run.ValidGames), (run.Crossroads, run.Path, run.LastCrossroads));
            Assert.InRange(PokelolEngine.CrossroadsIn(run)!.Value, 6, 9);
            Assert.Null(Play(run, win: true).Path);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.TakePath(run, null, DateTime.UtcNow));
        }

        /// <summary>
        /// The experience bar: two halves for a win, three under the sun of Shurima, one in the rain it fears, one more at the Dojo.
        /// </summary>
        /// <param name="weather">Weather.</param>
        /// <param name="path">Path followed.</param>
        /// <param name="level">Level after the win.</param>
        /// <param name="half">Whether half a level is left in the bar.</param>
        [Theory]
        [InlineData(null, null, 2, false)]
        [InlineData("sun", null, 2, true)]
        [InlineData("rain", null, 1, true)]
        [InlineData(null, "dojo", 2, true)]
        [InlineData("sun", "dojo", 3, false)]
        public void AWinFillsTheBarByHalves(string? weather, string? path, int level, bool half)
        {
            var (run, annie) = Run("shurima", weather);
            run.Path = path is null ? null : new PokelolPath { Kind = path, Left = 3 };

            Play(run, win: true);

            Assert.Equal((level, half), (annie.Level, annie.HalfLevel));
        }

        /// <summary>
        /// The affinity: a game tires twice as much under a sun the region fears and not at all in Ionia, and nobody cools down under
        /// Bandle City's umbrella.
        /// </summary>
        [Fact]
        public void TheSunTiresAndTheUmbrellaKeepsFriends()
        {
            int Affinity(string region, string weather)
            {
                var (run, annie) = Run(region, weather);
                Play(run, win: true);
                return annie.Affinity;
            }

            Assert.Equal((2, 0, 1), (Affinity("void", "sun"), Affinity("ionia", "sun"), Affinity("noxus", "sun")));

            var (rainy, _) = Run("bandle-city", "rain");
            rainy.Champions[1].Affinity = 2;
            Play(rainy, win: true);
            Assert.Equal(2, rainy.Champions[1].Affinity);
        }

        /// <summary>
        /// The captures on kills: twice as likely for Noxus in a storm and with the Scope Lens, none for who is lost in the fog.
        /// </summary>
        [Fact]
        public void TheKillDropsGoByTheWeatherAndTheItem()
        {
            var (run, annie) = Run("noxus", "storm");
            Assert.Equal(2, PokelolRuleBook.DropFactor(run, annie, DateTime.UtcNow));
            annie.Held = new PokelolHeldItem { Id = "scopeLens" };
            Assert.Equal(4, PokelolRuleBook.DropFactor(run, annie, DateTime.UtcNow));

            (annie.Region, run.Weather!.Kind) = ("demacia", "fog");
            Assert.Equal(0, PokelolRuleBook.DropFactor(run, annie, DateTime.UtcNow));
        }

        /// <summary>
        /// The regions are written on the champions once known, and every region likes at least one weather.
        /// </summary>
        [Fact]
        public void EveryRegionLikesAWeather()
        {
            var all = PokelolEngine.RegionWeathers();
            Assert.Equal(13, all.Count);
            Assert.All(all.Values, effects => Assert.Contains(effects.Values, e => e.Liked));
            Assert.All(all.Values, effects => Assert.Contains(effects.Values, e => !e.Liked));

            var (run, annie) = Run(null, null);
            PokelolEngine.LearnRegions(run, null);
            Assert.Null(annie.Region);
            PokelolEngine.LearnRegions(run, new PokelolTraits { Regions = { [Annie] = "noxus" } });
            Assert.Equal("noxus", annie.Region);
        }

        /// <summary>
        /// Five deaths to a champion make a nemesis. The first death to it is a critical hit; killing it in a game won pays 100
        /// gold and starts its count again.
        /// </summary>
        [Fact]
        public void TheNemesisStrikesAndIsAvenged()
        {
            var (run, annie) = Run(null, null);
            Play(run, win: true, deaths: 4, by: Zed);
            Assert.Null(PokelolEngine.Nemesis(run));
            Play(run, win: true, deaths: 1, by: Zed);
            Assert.Equal(("Zed", 5), (PokelolEngine.Nemesis(run)!.Name, PokelolEngine.Nemesis(run)!.Kills));
            Assert.Equal(40, annie.Hp);

            // One critical death, whatever the number: 4 + 2.
            var hit = Play(run, win: true, deaths: 2, by: Zed);
            Assert.Equal((1, 6, true, false), (hit.Wounds!.Criticals, hit.Wounds.Lost, hit.Nemesis!.Struck, hit.Nemesis.Avenged));

            // Killed in a defeat, or not killed in a win: no revenge.
            Play(run, win: false, kills: 1, by: Zed);
            Assert.Equal(7, PokelolEngine.Nemesis(run)!.Kills);

            run.Champions.Add(new PokelolChampion { Uid = "c9", Key = "9", Name = "Lux", Status = "dead", DeathAgainst = new PokelolChampionRef { Key = Zed, Name = "Zed" } });
            var gold = run.Gold;
            var revenge = Play(run, win: true, kills: 1, by: Zed);
            Assert.Equal((true, 100), (revenge.Nemesis!.Avenged, revenge.Nemesis.Gold));
            Assert.Equal(gold + revenge.Gold, run.Gold);
            Assert.Equal(revenge.No, run.Champions[^1].AvengedGame);
            Assert.Null(PokelolEngine.Nemesis(run));
        }

        /// <summary>
        /// A crossroads comes every 6 to 9 games that count, with two paths; passed without a choice, the next comes as late.
        /// </summary>
        [Fact]
        public void ACrossroadsComesAndIsPassed()
        {
            var (run, _) = Run(null, null);
            var reached = new List<int>();
            for (var n = 1; n <= 30; n++)
            {
                run.Champions[0].Hp = 50;
                var soon = PokelolEngine.CrossroadsIn(run);
                var rec = Play(run, win: true);
                Assert.Equal(run.Crossroads is not null, soon == 1);
                if (run.Crossroads is { } crossroads)
                {
                    Assert.Equal(2, crossroads.Paths.Distinct().Count());
                    Assert.Equal(crossroads.Paths.Contains("center") ? 3 : 0, crossroads.Trials.Count);
                    Assert.Contains("crossroads", rec.Arrives);
                    reached.Add(n);
                }
            }

            Assert.InRange(reached.Count, 3, 4);
            Assert.InRange(reached[0], 6, 9);
        }

        /// <summary>
        /// The way to the Pokémon Center: three monsters, each with a challenge that costs more when missed, and the whole team
        /// healed at the end.
        /// </summary>
        [Fact]
        public void TheWayToTheCenterHurtsThenHeals()
        {
            var (run, annie) = Run(null, null);
            run.LastCenter = 0;
            run.ValidGames = 9;
            run.Crossroads = new PokelolCrossroads
            {
                On = DateTime.UtcNow,
                Paths = new List<string> { "center", "dojo" },
                Trials = new List<PokelolTrial>
                {
                    new PokelolTrial { Monster = "gromp", Type = "deaths", N = 6, Hp = 6 },
                    new PokelolTrial { Monster = "wolves", Type = "takedowns", N = 8, Hp = 9 },
                    new PokelolTrial { Monster = "krugs", Type = "vision", N = 12, Hp = 12 },
                },
            };
            run.Rules.CenterMin = run.Rules.CenterMax = 50;
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.TakePath(run, "cave", DateTime.UtcNow));
            PokelolEngine.TakePath(run, "center", DateTime.UtcNow);

            var first = Play(run, win: true);
            Assert.Equal((true, 0), (first.Trial!.Done, first.Wounds!.Trial));
            var second = Play(run, win: true, kills: 3);
            Assert.Equal((false, 9, 41), (second.Trial!.Done, second.Wounds!.Trial, annie.Hp));
            var third = Play(run, win: true);
            Assert.Equal((12, true, 50), (third.Wounds!.Trial, third.Center, annie.Hp));
            Assert.Null(run.Path);
            Assert.Equal(run.ValidGames, run.LastCrossroads);
        }

        /// <summary>
        /// A missed challenge may kill, even in a win; the epitaph says so.
        /// </summary>
        [Fact]
        public void AMissedChallengeMayKill()
        {
            var (run, annie) = Run(null, null);
            annie.Hp = 9;
            run.Path = new PokelolPath { Kind = "center", Left = 2, Trials = new List<PokelolTrial> { new PokelolTrial(), new PokelolTrial { Monster = "wolves", Type = "vision", N = 12, Hp = 9 } } };

            Play(run, win: true);

            Assert.Equal("dead", annie.Status);
            Assert.EndsWith("Les Loups gardaient la route du Centre.", annie.Epitaph);
        }

        /// <summary>
        /// The cave: a storm as long as the path, then an item to hold; the sky turns with its end.
        /// </summary>
        [Fact]
        public void TheCaveHidesAnItem()
        {
            var (run, _) = Run(null, null);
            run.Crossroads = new PokelolCrossroads { Paths = new List<string> { "cave", "grass" } };
            PokelolEngine.TakePath(run, "cave", DateTime.UtcNow);
            for (var n = 0; n < 3; n++)
            {
                Assert.Equal(("storm", 3 - n), (run.Weather!.Kind, run.Weather.Left));
                Assert.Equal("storm", Play(run, win: true).Weather);
            }

            Assert.Null(run.Weather);
            var found = Assert.Single(run.Inventory, x => x.Value == 1).Key;
            Assert.Contains(PokelolEngine.HeldItems, i => i.Id == found);
        }

        /// <summary>
        /// The tall grass opens a capture game, the town leads to the merchant, and the Dojo refuses remedies.
        /// </summary>
        [Fact]
        public void TheOtherPathsKeepTheirWord()
        {
            var (grass, _) = Run(null, null);
            grass.Crossroads = new PokelolCrossroads { Paths = new List<string> { "grass" } };
            PokelolEngine.TakePath(grass, "grass", DateTime.UtcNow);
            Assert.Equal("capture", grass.NextEvent!.Kind);

            var (town, _) = Run(null, null);
            town.Path = new PokelolPath { Kind = "town", Left = 1 };
            Play(town, win: true);
            Assert.Equal((3, 3), (town.Merchant!.Offers.Count, town.Merchant.Left));

            var (dojo, annie) = Run(null, null);
            dojo.Path = new PokelolPath { Kind = "dojo", Left = 3 };
            dojo.Inventory["potion"] = 1;
            annie.Hp = 10;
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.UseItem(dojo, "potion", annie.Uid, DateTime.UtcNow));
            dojo.Path = null;
            PokelolEngine.UseItem(dojo, "potion", annie.Uid, DateTime.UtcNow);
            Assert.Equal(40, annie.Hp);
        }

        /// <summary>
        /// The cave chosen while a game was going on: that game ends under the fog it began with, ignored, and the storm waits for
        /// the next one.
        /// </summary>
        [Fact]
        public void TheCaveChosenDuringAGameWaitsForTheNext()
        {
            var (run, _) = Run(null, "fog");
            run.Weather!.On = DateTime.UtcNow.AddHours(-2);
            run.LiveSkins = new PokelolLiveSkins { GameId = "7000000000", Autofill = false };
            run.Crossroads = new PokelolCrossroads { Paths = new List<string> { "cave", "dojo" } };
            PokelolEngine.TakePath(run, "cave", DateTime.UtcNow);

            var rec = Play(run, win: true, during: true);
            Assert.Equal(("fog", null, 0, 0), (rec.Weather, rec.Path, rec.Gold, rec.Xp));
            Assert.Equal(("storm", 3), (run.Weather!.Kind, run.Path!.Left));

            rec = Play(run, win: true);
            Assert.Equal(("storm", "cave", 2), (rec.Weather, rec.Path, run.Path.Left));
        }

        /// <summary>
        /// The tall grass chosen while a game was going on: that game keeps its own event, and the next is the capture game.
        /// </summary>
        [Fact]
        public void TheGrassChosenDuringAGameWaitsForTheNext()
        {
            var (run, _) = Run(null, null);
            (run.Rules.EventChance, run.Rules.DoubleXpShare) = (100, 100);
            run.Crossroads = new PokelolCrossroads { Paths = new List<string> { "grass", "dojo" } };
            PokelolEngine.TakePath(run, "grass", DateTime.UtcNow);

            var rec = Play(run, win: true, during: true);
            Assert.Equal((false, "doubleXp", null), (rec.Capture, rec.Event!.Kind, rec.Path));
            Assert.Equal((1, 3, "capture"), (run.Rounds.Pending, run.Path!.Left, run.NextEvent!.Kind));

            rec = Play(run, win: true);
            Assert.Equal((true, "grass", 0), (rec.Capture, rec.Path, run.Rounds.Pending));
        }

        /// <summary>
        /// An item given while a game was going on does nothing in it: the band does not save from a defeat already on its way.
        /// </summary>
        /// <param name="during">Whether the game was going on.</param>
        /// <param name="status">What becomes of the champion.</param>
        [Theory]
        [InlineData(true, "dead")]
        [InlineData(false, "alive")]
        public void AnItemGivenDuringAGameWaitsForTheNext(bool during, string status)
        {
            var (run, annie) = Run(null, null);
            annie.Hp = 1;
            run.Inventory["focusBand"] = 1;
            PokelolEngine.HoldItem(run, annie.Uid, "focusBand", DateTime.UtcNow);

            var rec = Play(run, win: false, deaths: 5, during: during);

            Assert.Equal((status, during ? null : "focusBand"), (annie.Status, rec.Held));
        }

        /// <summary>
        /// The merchant waits at the end of the way to the town: due before it, he still comes once, and never to a run that just
        /// ended.
        /// </summary>
        [Fact]
        public void TheMerchantOfTheTownComesOnce()
        {
            var (run, annie) = Run(null, null);
            run.LastMerchant = -20;
            run.Path = new PokelolPath { Kind = "town", Left = 2 };
            Assert.Equal(2, PokelolEngine.MerchantIn(run));
            Assert.Empty(Play(run, win: true).Arrives);
            Assert.Equal(new[] { "merchant" }, Play(run, win: true).Arrives);
            Assert.Equal(3, run.Merchant!.Left);

            var (lost, last) = Run(null, null);
            (lost.LastMerchant, lost.LastCrossroads, last.Hp) = (-20, -20, 1);
            lost.Team.Remove("c2");
            var rec = Play(lost, win: false, deaths: 5);
            Assert.Equal(("over", 0), (lost.Status, rec.Arrives.Count));
            Assert.Equal((null, null), (lost.Merchant, lost.Crossroads));
        }

        /// <summary>
        /// How often a crossroads and the merchant come, and the price of what a champion holds, are rules.
        /// </summary>
        [Fact]
        public void TheJourneyIsSetByTheRules()
        {
            var (run, _) = Run(null, null);
            (run.Rules.CrossroadsMin, run.Rules.CrossroadsMax, run.Rules.MerchantMin, run.Rules.MerchantMax) = (2, 1, 4, 4);
            run.Rules.Prices = PokelolEngine.HeldItems.ToDictionary(i => i.Id, _ => 7);
            PokelolEngine.UpdateRules(run, run.Rules, DateTime.UtcNow);
            Assert.Equal((2, 4), (PokelolEngine.CrossroadsIn(run), PokelolEngine.MerchantIn(run)));

            run.LastMerchant = -20;
            Play(run, win: true);
            Assert.Equal(7, run.Merchant!.Offers[0].Price);
            Assert.Equal(450, PokelolRuleBook.DefaultRules().Prices["leftovers"]);
        }

        /// <summary>
        /// What each item held does in a game.
        /// </summary>
        /// <param name="item">Item held.</param>
        /// <param name="win">Whether the game is won.</param>
        /// <param name="hp">Health points before.</param>
        /// <param name="left">Health points after three deaths.</param>
        [Theory]
        [InlineData("leftovers", true, 50, 48)]
        [InlineData("assaultVest", false, 50, 36)]
        [InlineData("assaultVest", true, 50, 44)]
        [InlineData("focusBand", false, 10, 1)]
        [InlineData("focusBand", false, 1, 1)]
        public void AnItemHeldProtects(string item, bool win, int hp, int left)
        {
            var (run, annie) = Run(null, null);
            annie.Held = new PokelolHeldItem { Id = item };
            annie.Hp = hp;

            var rec = Play(run, win, deaths: 3);

            Assert.Equal(left, annie.Hp);
            Assert.Equal(item == "focusBand", rec.Wounds!.Saved);
            Assert.Equal(item == "focusBand", annie.Held is null);
        }

        /// <summary>
        /// The coin pays wins, the Multi Exp teaches the lowest of the PC and the bell halves the affinity lost.
        /// </summary>
        [Fact]
        public void AnItemHeldPaysTeachesAndSoothes()
        {
            var (run, annie) = Run(null, null);
            var plain = Play(run, win: true).Gold;
            annie.Held = new PokelolHeldItem { Id = "amuletCoin" };
            Assert.Equal(plain + 20, Play(run, win: true).Gold);

            annie.Held = new PokelolHeldItem { Id = "expShare" };
            run.Champions[2].Level = 4;
            run.Champions[3].Level = 2;
            Play(run, win: true);
            Play(run, win: false);
            Assert.Equal((4, false, 2, true), (run.Champions[2].Level, run.Champions[2].HalfLevel, run.Champions[3].Level, run.Champions[3].HalfLevel));

            // Its holder at the maximum still teaches.
            annie.Level = run.Rules.MaxLevel;
            Play(run, win: true);
            Assert.Equal((3, false), (run.Champions[3].Level, run.Champions[3].HalfLevel));

            var garen = run.Champions[1];
            (garen.Affinity, garen.Held) = (2, new PokelolHeldItem { Id = "sootheBell" });
            Play(run, win: true);
            Assert.Equal(2, garen.Affinity);
            Play(run, win: true);
            Assert.Equal(1, garen.Affinity);
        }

        /// <summary>
        /// An item is given to a champion of the team and stays three games; it goes with a champion that dies.
        /// </summary>
        [Fact]
        public void AnItemIsHeldForAWhile()
        {
            var (run, annie) = Run(null, null);
            run.Inventory["leftovers"] = 1;
            run.Inventory["amuletCoin"] = 1;
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.HoldItem(run, "c3", "leftovers", DateTime.UtcNow));
            PokelolEngine.HoldItem(run, annie.Uid, "leftovers", DateTime.UtcNow);
            Assert.Equal(0, run.Inventory["leftovers"]);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.HoldItem(run, "c2", "leftovers", DateTime.UtcNow));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.HoldItem(run, annie.Uid, null, DateTime.UtcNow));

            run.ValidGames += 3;
            PokelolEngine.HoldItem(run, annie.Uid, "amuletCoin", DateTime.UtcNow);
            Assert.Equal((1, 0, "amuletCoin"), (run.Inventory["leftovers"], run.Inventory["amuletCoin"], annie.Held!.Id));

            annie.Hp = 1;
            Play(run, win: false, deaths: 5);
            Assert.Equal(("dead", 0), (annie.Status, run.Inventory["amuletCoin"]));
            Assert.Null(annie.Held);
        }

        /// <summary>
        /// The merchant sells one article, then leaves; he does not wait for ever.
        /// </summary>
        [Fact]
        public void TheMerchantSellsOnce()
        {
            var (run, _) = Run(null, null);
            run.LastMerchant = -20;
            Play(run, win: true);
            var offers = run.Merchant!.Offers;
            Assert.Equal(3, offers.Count);
            Assert.InRange(offers[0].Price, 300, 500);
            Assert.True(offers[1].Price < offers[1].FullPrice);
            Assert.Null(PokelolEngine.MerchantIn(run));

            run.Gold = offers[2].Price - 1;
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.BuyFromMerchant(run, offers[2].Item, DateTime.UtcNow));
            run.Gold++;
            PokelolEngine.BuyFromMerchant(run, offers[2].Item, DateTime.UtcNow);
            Assert.Equal((0, 1), (run.Gold, run.Inventory[offers[2].Item]));
            Assert.Null(run.Merchant);
            Assert.InRange(PokelolEngine.MerchantIn(run)!.Value, 15, 20);

            run.Merchant = new PokelolMerchant { Left = 1, Offers = offers };
            Play(run, win: true);
            Assert.Null(run.Merchant);
        }

        /// <summary>
        /// Nothing of this reaches a run of former rules.
        /// </summary>
        [Fact]
        public void AnOlderRunKnowsNothingOfIt()
        {
            var (run, annie) = Run("shurima", "sun");
            run.Version = PokelolEngine.RulesV5;
            run.Rules.DefeatKills = false;
            for (var n = 0; n < 25; n++)
            {
                var rec = Play(run, win: true, deaths: 1, by: Zed);
                Assert.Null(rec.Region);
                Assert.Null(rec.Nemesis);
            }

            Assert.Equal((null, null, null), (PokelolEngine.CrossroadsIn(run), PokelolEngine.MerchantIn(run), PokelolEngine.Nemesis(run)));
            Assert.Null(run.Crossroads);
            Assert.Null(run.Merchant);
            Assert.False(annie.HalfLevel);
        }

        /// <summary>
        /// The epitaph says the rarest thing lived, then the end, from what the run recorded.
        /// </summary>
        [Fact]
        public void TheEpitaphTellsTheLife()
        {
            var (run, annie) = Run(null, null);
            (annie.Hp, annie.Stats.Mvps, annie.Stats.Games) = (4, 4, 30);
            Play(run, win: false, deaths: 3, by: Zed);
            Assert.Equal("Quatre fois MVP en 31 games. Il aura fallu trois fois Zed pour en venir à bout.", annie.Epitaph);

            // It stands on the road of the others, at the rank held then.
            var grave = Assert.Single(PokelolRunViews.Graves(run));
            Assert.Equal((annie.Uid, annie.Epitaph), (grave.Uid, grave.Epitaph));

            // Told once: bringing the champion back wipes it.
            run.Inventory["revive"] = 1;
            annie.Flowers.Add(new PokelolFlower { PlayerId = 2 });
            PokelolEngine.UseItem(run, "revive", annie.Uid, DateTime.UtcNow);
            Assert.Null(annie.Epitaph);
            Assert.Empty(annie.Flowers);
        }

        /// <summary>
        /// A flower per visitor on a grave, none from the owner, and an undo does not take them away.
        /// </summary>
        [Fact]
        public void FlowersComeFromTheOthers()
        {
            var (run, annie) = Run(null, null);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.LeaveFlower(run, annie.Uid, 8, "Kelko", DateTime.UtcNow));
            annie.Status = "dead";
            var before = PokelolJson.ReadRun(PokelolJson.Write(run));
            PokelolEngine.LeaveFlower(run, annie.Uid, 8, "Kelko", DateTime.UtcNow);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.LeaveFlower(run, annie.Uid, 8, "Kelko", DateTime.UtcNow));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.LeaveFlower(run, annie.Uid, run.PlayerId, "Moi", DateTime.UtcNow));

            PokelolEngine.KeepFlowers(before, run);
            Assert.Equal("Kelko", Assert.Single(before.Champions[0].Flowers).Name);
            Assert.NotNull(before.Champions[0].Epitaph);
        }

        /// <summary>
        /// The Pokédex gathers a champion's lives over the runs, latest first.
        /// </summary>
        [Fact]
        public void ThePokedexGathersTheRuns()
        {
            var (first, annie) = Run(null, null);
            (first.Id, annie.Status, annie.Level, annie.EvolutionStage) = (1, "dead", 12, 2);
            (annie.SkinNum, annie.SkinName) = (3, "Skin 3");
            annie.Stats = new PokelolChampionStats { Games = 20, Wins = 11, Mvps = 2 };
            var (second, shiny) = Run(null, null);
            (second.Id, second.Number, shiny.Shiny, shiny.Level, shiny.SkinNum) = (2, 2, true, 3, 3);
            shiny.Stats = new PokelolChampionStats { Games = 4, Wins = 1 };

            var entry = GetPokelolPokedexQueryHandler.Gather(new[] { first, second }).Single(x => x.Key == Annie);

            Assert.Equal((2, 12, 2, 1, 1), (entry.Captures, entry.Level, entry.Stage, entry.Shinies, entry.Deaths));
            Assert.Equal((24, 12, 2), (entry.Games, entry.Wins, entry.Mvps));
            Assert.Equal((3, true), (Assert.Single(entry.Skins).Num, entry.Skins[0].Shiny));
            Assert.Equal(new[] { 2, 1 }, entry.Runs.Select(r => r.RunId));
        }

        /// <summary>
        /// A champion the nemesis killed is avenged on it, even one that fell against another lane opponent.
        /// </summary>
        [Fact]
        public void TheNemesisAnswersForThoseItKilled()
        {
            var (run, annie) = Run(null, null);
            annie.Hp = 4;
            Play(run, false, deaths: 5, by: Zed);
            (annie.Uid, annie.DeathAgainst) = ("fallen", new PokelolChampionRef { Key = Garen, Name = "Garen" });
            run.Champions.Add(new PokelolChampion { Uid = "c1", Key = Annie, ChampionId = "Annie", Name = "Annie", Hp = 50, Kit = new PokelolKit { Recorded = true } });
            run.Team = new List<string> { "c1", "c2" };

            Play(run, true, kills: 1, by: Zed);

            Assert.Equal(("dead", 2), (annie.Status, annie.AvengedGame));
        }

        /// <summary>
        /// A run already started meets its first crossroads and merchant a full wait from now, counted once.
        /// </summary>
        [Fact]
        public void ARunAlreadyStartedWaitsFromNow()
        {
            var (run, _) = Run(null, null);
            run.ValidGames = 40;

            PokelolEngine.UpgradeRun(run);

            Assert.InRange(PokelolEngine.CrossroadsIn(run)!.Value, 6, 9);
            Assert.InRange(PokelolEngine.MerchantIn(run)!.Value, 15, 20);
            run.ValidGames = 45;
            PokelolEngine.UpgradeRun(run);
            Assert.Equal((40, 40), (run.LastCrossroads, run.LastMerchant));
        }

        private static PokelolGameRecord Play(PokelolRunState run, bool win, int deaths = 0, int kills = 0, string? by = null, bool seedless = false, bool during = false)
        {
            // Every choice is made now: a game that ends in an hour was launched after it, one that ends now was going on.
            // A seed without a freeze from the snow, when a test counts health points.
            var id = seedless ? "7000000021" : $"{7000000000 + run.Games.Count}";
            return PokelolEngine.ApplyGame(
                run,
                new PokelolNormalizedGame
                {
                    GameId = id,
                    MatchId = $"EUW1_{id}",
                    QueueId = 420,
                    EndedOn = DateTime.UtcNow.AddHours(during ? 0 : 1),
                    Duration = 1800,
                    Me = new PokelolNormalizedPlayer { ChampionKey = Annie, Win = win, Deaths = deaths, Kills = kills, KillParticipation = 30 },
                    Enemies = by is null ? new List<PokelolNormalizedEnemy>() : new List<PokelolNormalizedEnemy> { new PokelolNormalizedEnemy { ChampionKey = by, KilledMe = deaths, KillsByMe = kills } },
                },
                new PokelolContext
                {
                    Catalog = new DataDragonCatalog { Version = "test", Champions = new[] { ("Annie", Annie), ("Garen", Garen), ("Zed", Zed) }.Select(c => new DataDragonChampion { Id = c.Item1, Key = c.Item2, Name = c.Item1 }).ToList() },
                    Now = DateTime.UtcNow,
                    Rng = new Random(3),
                }).Game!;
        }

        // Annie and Garen in the team, Ahri and Lux on the PC; no luck, event, rest nor weather but the one asked.
        private static (PokelolRunState Run, PokelolChampion Annie) Run(string? region, string? weather)
        {
            var rules = PokelolRuleBook.DefaultRules();
            (rules.PlacementGames, rules.CheckBuild, rules.LeaveAfter, rules.ObedienceLimit) = (0, false, 0, 0);
            rules.LeaveChances = new List<int>();
            (rules.EventChance, rules.RocketChance, rules.CriticalChance, rules.DodgeChance, rules.AilmentChance, rules.FreezeChance, rules.PcTrapChance) = (0, 0, 0, 0, 0, 0, 0);
            (rules.KillDropChance, rules.KillDropStep) = (0, 0);
            rules.WeatherChances = new Dictionary<string, int>();
            var run = new PokelolRunState
            {
                Id = 1,
                PlayerId = 7,
                Number = 1,
                Status = "active",
                Rules = rules,
                Version = PokelolEngine.RulesV6,
                Seq = 5,
                Weather = weather is null ? null : new PokelolWeather { Kind = weather, Left = 3 },
                Champions = new[] { (Annie, "Annie"), (Garen, "Garen"), ("103", "Ahri"), ("99", "Lux") }
                    .Select((c, i) => new PokelolChampion { Uid = $"c{i + 1}", Key = c.Item1, ChampionId = c.Item2, Name = c.Item2, Hp = rules.ChampionHp, Region = i == 0 ? region : null, Kit = new PokelolKit { Recorded = true } })
                    .ToList(),
                Team = new List<string> { "c1", "c2" },
                Pc = new List<string> { "c3", "c4" },
            };
            return (run, run.Champions[0]);
        }
    }
}
