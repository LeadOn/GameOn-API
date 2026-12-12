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
    /// What the API serves so a front only shows the rules, never decides them: the slots each level opens, the summoner
    /// spells allowed, who may parent an egg and what it could hatch, the refusals' codes and the shiny flag.
    /// </summary>
    public class PokelolFrontContractTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 12, 20, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// One extra item per level from 2 (nine at most), one extra spell at levels 3, 5 and 8: the meta's table is the
        /// rule the actions apply, for every level a champion reaches.
        /// </summary>
        [Fact]
        public void TheLevelTableIsTheRule()
        {
            var slots = PokelolRuleBook.LevelSlots();
            Assert.Equal(Enumerable.Range(1, PokelolRuleBook.TopLevel), slots.Keys.OrderBy(k => k));
            Assert.Equal((0, 0), (slots[1].Items, slots[1].Spells));
            Assert.Equal((1, 0), (slots[2].Items, slots[2].Spells));
            Assert.Equal((2, 1), (slots[3].Items, slots[3].Spells));
            Assert.Equal((4, 2), (slots[5].Items, slots[5].Spells));
            Assert.Equal((7, 3), (slots[8].Items, slots[8].Spells));
            Assert.Equal((9, 3), (slots[10].Items, slots[10].Spells));
            Assert.All(slots, x => Assert.Equal((PokelolRuleBook.ExtraSlotsAt(x.Key), PokelolRuleBook.SpellSlotsAt(x.Key)), (x.Value.Items, x.Value.Spells)));
        }

        /// <summary>
        /// The meta lists every summoner spell an action accepts, Flash first, with its icon's Data Dragon ID.
        /// </summary>
        [Fact]
        public void TheMetaListsTheSpellsAllowed()
        {
            var spells = PokelolRuleBook.SummonerSpells();
            Assert.Equal(PokelolRuleBook.RiftSpells.Keys.OrderBy(k => k), spells.Select(s => s.Id).OrderBy(k => k));
            Assert.Equal((4, "Saut éclair", "SummonerFlash"), (spells[0].Id, spells[0].Name, spells[0].Key));
            Assert.Contains(spells, s => s.Id == 11 && s.Key == "SummonerSmite" && s.Name == "Châtiment");
            Assert.All(spells, s => Assert.StartsWith("Summoner", s.Key));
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
            Assert.Equal((4, 2, 0, true), (annie.ExtraItemSlots, annie.ExtraSpellSlots, annie.EggWait, annie.EggParent));
            var garen = dto.ChampionStatus["c2"];
            Assert.Equal((0, 0, 3, false), (garen.ExtraItemSlots, garen.ExtraSpellSlots, garen.EggWait, garen.EggParent));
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
