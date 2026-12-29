// <copyright file="PokelolFrontContractTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Domain;
    using GameOn.External.DataDragon.Models;
    using Xunit;

    /// <summary>
    /// What the API serves so a front only shows the rules, never decides them: the item slots each level opens, who may
    /// parent an egg and what it could hatch, the refusals' codes and the shiny flag.
    /// </summary>
    public class PokelolFrontContractTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 12, 20, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// One extra item per level from 2 (nine at most): the meta's table is the rule the actions apply, for every level a
        /// champion reaches.
        /// </summary>
        [Fact]
        public void TheLevelTableIsTheRule()
        {
            var slots = PokelolRuleBook.LevelSlots();
            Assert.Equal(Enumerable.Range(1, PokelolRuleBook.TopLevel), slots.Keys.OrderBy(k => k));
            Assert.Equal(new[] { 0, 1, 2, 4, 7, 9 }, new[] { 1, 2, 3, 5, 8, 10 }.Select(level => slots[level].Items));
            Assert.All(slots, x => Assert.Equal(PokelolRuleBook.ExtraSlotsAt(x.Key), x.Value.Items));
        }

        /// <summary>
        /// Each living champion's status says how many extra slots its level opens and how long before it may parent an
        /// egg again.
        /// </summary>
        [Fact]
        public void EachChampionSaysItsSlotsAndItsEggWait()
        {
            var run = EggRun();
            run.Champions[0].Level = 5;
            run.Champions[1].Level = 1;
            run.Champions[1].EggCooldownUntil = run.ValidGames + 3;

            var dto = PokelolRunViews.Dto(new PokelolRun { Id = run.Id, PlayerId = run.PlayerId }, run, new Player { Id = run.PlayerId }, null, Now);

            var annie = dto.ChampionStatus["c1"];
            Assert.Equal((4, 0, true), (annie.ExtraItemSlots, annie.EggWait, annie.EggParent));
            var garen = dto.ChampionStatus["c2"];
            Assert.Equal((0, 3, false), (garen.ExtraItemSlots, garen.EggWait, garen.EggParent));
            Assert.False(dto.ChampionStatus.ContainsKey("c3"));
            Assert.False(PokelolRuleBook.CanParentEgg(run, run.Champions[2]));
        }

        /// <summary>
        /// The preview gives what the buy would lay: the champions not yet in the run sharing a parent's position or
        /// region, and nothing drawn.
        /// </summary>
        [Fact]
        public void ThePreviewIsWhatTheEggWouldHold()
        {
            var run = EggRun();
            var before = PokelolJson.Write(run);

            var annie = PokelolEngine.EggPreview(run, new[] { "c1" }, Traits(), Catalog());
            Assert.Equal(new[] { "MID" }, annie.Roles);
            Assert.Empty(annie.Regions);
            Assert.Equal(new[] { "103", "99" }, annie.Pool);
            Assert.Equal("chosen", annie.Parents.Single().How);

            var both = PokelolEngine.EggPreview(run, new[] { "c1", "c2", "c1" }, Traits(), Catalog());
            Assert.Equal(new[] { "MID", "TOP" }, both.Roles);
            Assert.Equal(new[] { "demacia" }, both.Regions);
            Assert.Equal(new[] { "Demacia" }, both.RegionNames);
            Assert.Equal(new[] { "103", "122", "99" }, both.Pool);
            Assert.Equal(before, PokelolJson.Write(run));

            var ctx = new PokelolContext { Catalog = Catalog(), Traits = Traits(), Now = Now };
            PokelolEngine.BuyItem(run, "egg_legend", new[] { "c1", "c2" }, ctx);
            Assert.Equal(both.Pool, run.Eggs.Single().Pool);
            Assert.Equal(run.Rules.EggCooldown, PokelolRuleBook.EggWait(run, run.Champions[0]));
            Assert.False(PokelolRuleBook.CanParentEgg(run, run.Champions[0]));
        }

        /// <summary>
        /// The preview refuses what the buy refuses, with the same words: a parent waiting, a fallen one, too few or too
        /// many; and says when positions and regions are unknown.
        /// </summary>
        [Fact]
        public void ThePreviewRefusesWhatTheBuyRefuses()
        {
            var run = EggRun();
            run.Champions[1].EggCooldownUntil = run.ValidGames + 2;

            var waiting = Assert.Throws<PokelolEngineException>(() => PokelolEngine.EggPreview(run, new[] { "c2" }, Traits(), Catalog()));
            Assert.Equal((400, PokelolErrorCodes.Refused), (waiting.StatusCode, waiting.Code));
            Assert.Contains("2 game(s)", waiting.Message, StringComparison.Ordinal);

            var bought = Assert.Throws<PokelolEngineException>(() => PokelolEngine.BuyItem(run, "egg_legend", new[] { "c1", "c2" }, new PokelolContext { Catalog = Catalog(), Traits = Traits(), Now = Now }));
            Assert.Equal(waiting.Message, bought.Message);

            Assert.Throws<PokelolEngineException>(() => PokelolEngine.EggPreview(run, new[] { "c3" }, Traits(), Catalog()));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.EggPreview(run, Array.Empty<string>(), Traits(), Catalog()));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.EggPreview(run, new[] { "c1", "c2", "c3" }, Traits(), Catalog()));

            var down = Assert.Throws<PokelolEngineException>(() => PokelolEngine.EggPreview(run, new[] { "c1" }, null, Catalog()));
            Assert.Equal((503, PokelolErrorCodes.Unavailable), (down.StatusCode, down.Code));
        }

        /// <summary>
        /// Every refusal carries a code: its own when it has one, its status's otherwise.
        /// </summary>
        [Fact]
        public void EveryRefusalHasACode()
        {
            Assert.Equal(PokelolErrorCodes.Refused, new PokelolEngineException("Non.").Code);
            Assert.Equal(PokelolErrorCodes.Unauthenticated, new PokelolEngineException("Non.", 401).Code);
            Assert.Equal(PokelolErrorCodes.Forbidden, new PokelolEngineException("Non.", 403).Code);
            Assert.Equal(PokelolErrorCodes.NotFound, new PokelolEngineException("Non.", 404).Code);
            Assert.Equal(PokelolErrorCodes.Conflict, new PokelolEngineException("Non.", 409).Code);
            Assert.Equal(PokelolErrorCodes.Unavailable, new PokelolEngineException("Non.", 503).Code);
            Assert.Equal("run_changed", new PokelolEngineException("Non.", 409, PokelolErrorCodes.RunChanged).Code);
        }

        /// <summary>
        /// A champion dropped shiny says so on its toast, not only in its title.
        /// </summary>
        /// <param name="shinyOdds">One chance in this many of a shiny; 0 for none.</param>
        [Theory]
        [InlineData(1)]
        [InlineData(0)]
        public void AShinyDropSaysSo(int shinyOdds)
        {
            var run = EggRun();
            run.Rules.KillDropChance = 100;
            run.Rules.ShinyOdds = shinyOdds;
            var game = new PokelolNormalizedGame
            {
                GameId = "EUW1_1",
                MatchId = "EUW1_1",
                QueueId = 420,
                EndedOn = Now,
                Duration = 1800,
                Me = new PokelolNormalizedPlayer { ChampionKey = "86", Win = true },
                Enemies = { new PokelolNormalizedEnemy { ChampionKey = "99", KillsByMe = 1 } },
            };

            var outcome = PokelolEngine.ApplyGame(run, game, new PokelolContext { Catalog = Catalog(), Now = Now });

            var drop = Assert.Single(outcome.Toasts, t => t.Kind == "drop");
            Assert.Equal(shinyOdds == 1, drop.Shiny);
            Assert.Equal(shinyOdds == 1, drop.Title.StartsWith("✦ SHINY ! ", StringComparison.Ordinal));
            Assert.Equal(drop.Shiny, run.Champions.Single(c => c.Uid == drop.Uid).Shiny);
        }

        /// <summary>
        /// From version 6 an egg hatches after one game with each parent, won or lost: a lost one only takes that parent's
        /// position and region out of what may hatch, and two lost ones open it to every champion.
        /// </summary>
        /// <param name="withAnnie">Whether the game with Annie (mid) is won.</param>
        /// <param name="withGaren">Whether the game with Garen (top, Demacia) is won.</param>
        /// <param name="mayHatch">Keys that may hatch.</param>
        [Theory]
        [InlineData(true, true, new[] { "99", "103", "122" })]
        [InlineData(true, false, new[] { "99", "103" })]
        [InlineData(false, true, new[] { "99", "122" })]
        [InlineData(false, false, new[] { "99", "103", "122", "201" })]
        public void AnEggKeepsTheParentsWonWith(bool withAnnie, bool withGaren, string[] mayHatch)
        {
            var hatched = new HashSet<string>();
            for (var seed = 0; seed < 60; seed++)
            {
                var run = EggRun();
                run.Rules.PlacementGames = 0;
                var ctx = new PokelolContext { Catalog = Catalog(), Traits = Traits(), Now = Now, Rng = new Random(seed) };
                PokelolEngine.BuyItem(run, "egg_legend", new[] { "c1", "c2" }, ctx);
                var egg = run.Eggs.Single();
                Assert.Equal(new[] { "Gagne une game avec Annie", "Gagne une game avec Garen" }, egg.Goals.Select(g => g.Label));

                // Already going on when the egg was laid.
                Play(run, PokelolTestData.Annie, !withAnnie, Now.AddMinutes(10), ctx);
                Assert.DoesNotContain(egg.Goals, g => g.Done || g.Lost);

                Play(run, PokelolTestData.Annie, withAnnie, Now.AddMinutes(60), ctx);
                Assert.Equal((withAnnie, !withAnnie), (egg.Goals[0].Done, egg.Goals[0].Lost));
                Assert.Equal("incubating", egg.Status);
                Play(run, "86", withGaren, Now.AddMinutes(120), ctx);

                Assert.Equal("hatched", egg.Status);
                hatched.Add(run.Champions.Single(c => c.Uid == egg.ResultUid).Key);
            }

            Assert.Equal(mayHatch.OrderBy(k => k), hatched.OrderBy(k => k));
        }

        /// <summary>
        /// A parent gone before its game counts as a game lost: the egg still hatches.
        /// </summary>
        [Fact]
        public void AnEggHatchesWithoutAFallenParent()
        {
            var run = EggRun();
            run.Rules.PlacementGames = 0;
            var ctx = new PokelolContext { Catalog = Catalog(), Traits = Traits(), Now = Now };
            PokelolEngine.BuyItem(run, "egg_legend", new[] { "c1", "c2" }, ctx);
            run.Champions[1].Status = "dead";
            run.Team.Remove("c2");

            Play(run, PokelolTestData.Annie, true, Now.AddMinutes(60), ctx);

            var egg = run.Eggs.Single();
            Assert.Equal((true, true, "hatched"), (egg.Goals[0].Done, egg.Goals[1].Lost, egg.Status));
        }

        /// <summary>
        /// The daycare takes two healthy champions until the next game, keeps them for a few games that count, then gives them back with
        /// an egg of theirs. Meanwhile they cannot be played.
        /// </summary>
        [Fact]
        public void TheDaycareGivesAnEgg()
        {
            var run = DaycareRun();
            var ctx = new PokelolContext { Catalog = Catalog(), Traits = Traits(), Now = Now };
            Play(run, PokelolTestData.Annie, true, Now, ctx);
            Assert.Equal(("open", true), (run.Games.Last().Daycare, run.Daycare is { Uids.Count: 0 }));

            Assert.Throws<PokelolEngineException>(() => PokelolEngine.LeaveAtDaycare(run, new[] { "c1" }, ctx));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.LeaveAtDaycare(run, new[] { "c1", "c3" }, ctx));
            run.Champions[1].Ailment = new PokelolAilment { Kind = "poison", Left = 2, From = "Teemo" };
            var sick = Assert.Throws<PokelolEngineException>(() => PokelolEngine.LeaveAtDaycare(run, new[] { "c1", "c2" }, ctx));
            Assert.StartsWith("Garen est malade", sick.Message);
            run.Champions[1].Ailment = null;
            PokelolEngine.LeaveAtDaycare(run, new[] { "c1", "c2" }, ctx);
            Assert.All(run.Champions.Take(2), c => Assert.Equal("daycare", c.Status));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.LeaveAtDaycare(run, new[] { "c1", "c2" }, ctx));
            var stay = run.Daycare!.Left;
            Assert.InRange(stay, 3, 5);

            Play(run, "86", true, Now.AddHours(1), ctx);
            Assert.Equal("Garen est à la Pension", run.Games.Last().InvalidReason);
            for (var n = 1; n <= stay; n++)
            {
                Assert.Empty(run.Eggs);
                Play(run, "99", true, Now.AddHours(1 + n), ctx);
            }

            Assert.Equal(("back", null), (run.Games.Last().Daycare, run.Daycare));
            Assert.All(run.Champions.Take(2), c => Assert.Equal("alive", c.Status));
            var egg = run.Eggs.Single();
            Assert.Equal(("daycare", "incubating"), (egg.Rarity, egg.Status));
            Assert.Equal(new[] { "c1", "c2" }, egg.Parents.Select(p => p.Uid));
        }

        /// <summary>
        /// Nobody left there before the next game launched: the daycare is gone. A game already going on does not close it.
        /// </summary>
        [Fact]
        public void TheDaycareDoesNotWait()
        {
            var run = DaycareRun();
            var ctx = new PokelolContext { Catalog = Catalog(), Traits = Traits(), Now = Now };
            Play(run, PokelolTestData.Annie, true, Now, ctx);
            Play(run, PokelolTestData.Annie, true, Now.AddMinutes(20), ctx);
            Assert.NotNull(run.Daycare);

            Play(run, PokelolTestData.Annie, true, Now.AddMinutes(60), ctx);
            Assert.Null(run.Daycare);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.LeaveAtDaycare(run, new[] { "c1", "c2" }, ctx));
        }

        /// <summary>
        /// A champion left at the daycare while its game was going on still plays that game, which does not shorten its stay.
        /// </summary>
        [Fact]
        public void TheDaycareDoesNotUndoAGameGoingOn()
        {
            var run = DaycareRun();
            var ctx = new PokelolContext { Catalog = Catalog(), Traits = Traits(), Now = Now };
            Play(run, PokelolTestData.Annie, true, Now, ctx);
            PokelolEngine.LeaveAtDaycare(run, new[] { "c1", "c2" }, ctx);
            var stay = run.Daycare!.Left;

            Play(run, PokelolTestData.Annie, false, Now.AddMinutes(20), ctx, deaths: 5);

            Assert.True(run.Games.Last().Valid);
            Assert.Equal((20, "daycare", stay), (run.Champions[0].Hp, run.Champions[0].Status, run.Daycare!.Left));
        }

        /// <summary>
        /// Both champions left are back at once when nobody else can be played: the run goes on.
        /// </summary>
        [Fact]
        public void TheDaycareNeverEndsARun()
        {
            var run = DaycareRun();
            var ctx = new PokelolContext { Catalog = Catalog(), Traits = Traits(), Now = Now };
            Play(run, PokelolTestData.Annie, true, Now, ctx);
            PokelolEngine.LeaveAtDaycare(run, new[] { "c1", "c2" }, ctx);
            run.Champions.Single(c => c.Uid == "c4").Hp = 1;

            Play(run, "99", false, Now.AddHours(1), ctx, deaths: 9);

            Assert.Equal("dead", run.Champions.Single(c => c.Uid == "c4").Status);
            Assert.Equal(("active", 1), (run.Status, run.Eggs.Count));
            Assert.All(run.Champions.Take(2), c => Assert.Equal("alive", c.Status));
        }

        // Annie, Garen and Lux in the team, the daycare after the next game, and nothing else on the way.
        private static PokelolRunState DaycareRun()
        {
            var run = EggRun();
            run.Champions.Add(new PokelolChampion { Uid = "c4", ChampionId = "Lux", Key = "99", Name = "Lux", Status = "alive", Level = 1, Hp = 50 });
            run.Team.Add("c4");
            run.Champions.ForEach(c => c.Hp = 50);
            var r = run.Rules;
            (r.PlacementGames, r.EventChance, r.RocketChance, r.PcTrapChance, r.CriticalChance, r.DodgeChance) = (0, 0, 0, 0, 0, 0);
            (r.DaycareMin, r.DaycareMax, run.LastDaycare) = (13, 13, 0);
            r.WeatherChances = r.WeatherChances!.ToDictionary(x => x.Key, _ => 0);
            return run;
        }

        private static void Play(PokelolRunState run, string key, bool win, DateTime endedOn, PokelolContext ctx, int deaths = 0)
            => PokelolEngine.ApplyGame(run, new PokelolNormalizedGame { GameId = $"{endedOn.Ticks}", MatchId = $"EUW1_{endedOn.Ticks}", QueueId = 420, EndedOn = endedOn, Duration = 1800, Me = new PokelolNormalizedPlayer { ChampionKey = key, Win = win, Deaths = deaths } }, ctx);

        // Annie and Garen alive, Lux fallen; the shop open and gold enough for any egg.
        private static PokelolRunState EggRun()
        {
            PokelolChampion Champion(string uid, string key, string name, string status) => new PokelolChampion
            {
                Uid = uid,
                ChampionId = name,
                Key = key,
                Name = name,
                Status = status,
                Level = 1,
                Build = "AP",
                Kit = new PokelolKit { Items = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 }, Keystone = 8112, From = "opgg", Recorded = true },
            };

            var run = new PokelolRunState
            {
                Id = 1,
                PlayerId = 7,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Rules = PokelolRuleBook.DefaultRules(),
                Version = PokelolEngine.CurrentVersion,
                Upgrades = new List<string> { "pc-free" },
                Gold = 5000,
                ValidGames = 12,
                Seq = 3,
                Champions = new List<PokelolChampion>
                {
                    Champion("c1", PokelolTestData.Annie, "Annie", "alive"),
                    Champion("c2", "86", "Garen", "alive"),
                    Champion("c3", "999", "Fallen", "dead"),
                },
                Team = new List<string> { "c1", "c2" },
            };
            run.Rules.CheckBuild = false;
            return run;
        }

        private static DataDragonCatalog Catalog() => new DataDragonCatalog
        {
            Champions = new List<DataDragonChampion>
            {
                new DataDragonChampion { Id = "Annie", Key = PokelolTestData.Annie, Name = "Annie" },
                new DataDragonChampion { Id = "Garen", Key = "86", Name = "Garen" },
                new DataDragonChampion { Id = "Lux", Key = "99", Name = "Lux" },
                new DataDragonChampion { Id = "Ahri", Key = "103", Name = "Ahri" },
                new DataDragonChampion { Id = "Darius", Key = "122", Name = "Darius" },
                new DataDragonChampion { Id = "Braum", Key = "201", Name = "Braum" },
            },
        };

        // Annie mid without a region; Garen top from Demacia; Lux mid from Demacia; Ahri mid; Darius top; Braum support.
        private static PokelolTraits Traits() => new PokelolTraits
        {
            Roles = new Dictionary<string, string> { [PokelolTestData.Annie] = "MID", ["86"] = "TOP", ["99"] = "MID", ["103"] = "MID", ["122"] = "TOP", ["201"] = "SUPPORT" },
            Regions = new Dictionary<string, string> { ["86"] = "demacia", ["99"] = "demacia", ["122"] = "noxus", ["201"] = "freljord" },
            RegionNames = new Dictionary<string, string> { ["demacia"] = "Demacia", ["noxus"] = "Noxus", ["freljord"] = "Freljord" },
        };
    }
}
