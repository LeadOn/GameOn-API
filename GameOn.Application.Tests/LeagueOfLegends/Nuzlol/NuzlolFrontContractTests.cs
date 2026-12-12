// <copyright file="NuzlolFrontContractTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Nuzlol
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Domain;
    using GameOn.External.DataDragon.Models;
    using Xunit;

    /// <summary>
    /// What the API serves so a front only shows the rules, never decides them: the slots each level opens, the summoner
    /// spells allowed, who may parent an egg and what it could hatch, the refusals' codes and the shiny flag.
    /// </summary>
    public class NuzlolFrontContractTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 12, 20, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// One extra item per level from 2 (nine at most), one extra spell at levels 3, 5 and 8: the meta's table is the
        /// rule the actions apply, for every level a champion reaches.
        /// </summary>
        [Fact]
        public void TheLevelTableIsTheRule()
        {
            var slots = NuzlolRuleBook.LevelSlots();
            Assert.Equal(Enumerable.Range(1, NuzlolRuleBook.TopLevel), slots.Keys.OrderBy(k => k));
            Assert.Equal((0, 0), (slots[1].Items, slots[1].Spells));
            Assert.Equal((1, 0), (slots[2].Items, slots[2].Spells));
            Assert.Equal((2, 1), (slots[3].Items, slots[3].Spells));
            Assert.Equal((4, 2), (slots[5].Items, slots[5].Spells));
            Assert.Equal((7, 3), (slots[8].Items, slots[8].Spells));
            Assert.Equal((9, 3), (slots[10].Items, slots[10].Spells));
            Assert.All(slots, x => Assert.Equal((NuzlolRuleBook.ExtraSlotsAt(x.Key), NuzlolRuleBook.SpellSlotsAt(x.Key)), (x.Value.Items, x.Value.Spells)));
        }

        /// <summary>
        /// The meta lists every summoner spell an action accepts, Flash first, with its icon's Data Dragon ID.
        /// </summary>
        [Fact]
        public void TheMetaListsTheSpellsAllowed()
        {
            var spells = NuzlolRuleBook.SummonerSpells();
            Assert.Equal(NuzlolRuleBook.RiftSpells.Keys.OrderBy(k => k), spells.Select(s => s.Id).OrderBy(k => k));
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

            var dto = NuzlolRunViews.Dto(new NuzlolRun { Id = run.Id, PlayerId = run.PlayerId }, run, new Player { Id = run.PlayerId }, null, Now);

            var annie = dto.ChampionStatus["c1"];
            Assert.Equal((4, 2, 0, true), (annie.ExtraItemSlots, annie.ExtraSpellSlots, annie.EggWait, annie.EggParent));
            var garen = dto.ChampionStatus["c2"];
            Assert.Equal((0, 0, 3, false), (garen.ExtraItemSlots, garen.ExtraSpellSlots, garen.EggWait, garen.EggParent));
            Assert.False(dto.ChampionStatus.ContainsKey("c3"));
            Assert.False(NuzlolRuleBook.CanParentEgg(run, run.Champions[2]));
        }

        /// <summary>
        /// The preview gives what the buy would lay: the champions not yet in the run sharing a parent's position or
        /// region, and nothing drawn.
        /// </summary>
        [Fact]
        public void ThePreviewIsWhatTheEggWouldHold()
        {
            var run = EggRun();
            var before = NuzlolJson.Write(run);

            var annie = NuzlolEngine.EggPreview(run, new[] { "c1" }, Traits(), Catalog());
            Assert.Equal(new[] { "MID" }, annie.Roles);
            Assert.Empty(annie.Regions);
            Assert.Equal(new[] { "103", "99" }, annie.Pool);
            Assert.Equal("chosen", annie.Parents.Single().How);

            var both = NuzlolEngine.EggPreview(run, new[] { "c1", "c2", "c1" }, Traits(), Catalog());
            Assert.Equal(new[] { "MID", "TOP" }, both.Roles);
            Assert.Equal(new[] { "demacia" }, both.Regions);
            Assert.Equal(new[] { "Demacia" }, both.RegionNames);
            Assert.Equal(new[] { "103", "122", "99" }, both.Pool);
            Assert.Equal(before, NuzlolJson.Write(run));

            var ctx = new NuzlolContext { Catalog = Catalog(), Traits = Traits(), Now = Now };
            NuzlolEngine.BuyItem(run, "egg_legend", new[] { "c1", "c2" }, ctx);
            Assert.Equal(both.Pool, run.Eggs.Single().Pool);
            Assert.Equal(run.Rules.EggCooldown, NuzlolRuleBook.EggWait(run, run.Champions[0]));
            Assert.False(NuzlolRuleBook.CanParentEgg(run, run.Champions[0]));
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

            var waiting = Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.EggPreview(run, new[] { "c2" }, Traits(), Catalog()));
            Assert.Equal((400, NuzlolErrorCodes.Refused), (waiting.StatusCode, waiting.Code));
            Assert.Contains("2 game(s)", waiting.Message, StringComparison.Ordinal);

            var bought = Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.BuyItem(run, "egg_legend", new[] { "c1", "c2" }, new NuzlolContext { Catalog = Catalog(), Traits = Traits(), Now = Now }));
            Assert.Equal(waiting.Message, bought.Message);

            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.EggPreview(run, new[] { "c3" }, Traits(), Catalog()));
            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.EggPreview(run, Array.Empty<string>(), Traits(), Catalog()));
            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.EggPreview(run, new[] { "c1", "c2", "c3" }, Traits(), Catalog()));

            var down = Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.EggPreview(run, new[] { "c1" }, null, Catalog()));
            Assert.Equal((503, NuzlolErrorCodes.Unavailable), (down.StatusCode, down.Code));
        }

        /// <summary>
        /// Every refusal carries a code: its own when it has one, its status's otherwise.
        /// </summary>
        [Fact]
        public void EveryRefusalHasACode()
        {
            Assert.Equal(NuzlolErrorCodes.Refused, new NuzlolEngineException("Non.").Code);
            Assert.Equal(NuzlolErrorCodes.Unauthenticated, new NuzlolEngineException("Non.", 401).Code);
            Assert.Equal(NuzlolErrorCodes.Forbidden, new NuzlolEngineException("Non.", 403).Code);
            Assert.Equal(NuzlolErrorCodes.NotFound, new NuzlolEngineException("Non.", 404).Code);
            Assert.Equal(NuzlolErrorCodes.Conflict, new NuzlolEngineException("Non.", 409).Code);
            Assert.Equal(NuzlolErrorCodes.Unavailable, new NuzlolEngineException("Non.", 503).Code);
            Assert.Equal("run_changed", new NuzlolEngineException("Non.", 409, NuzlolErrorCodes.RunChanged).Code);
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
            var game = new NuzlolNormalizedGame
            {
                GameId = "EUW1_1",
                MatchId = "EUW1_1",
                QueueId = 420,
                EndedOn = Now,
                Duration = 1800,
                Me = new NuzlolNormalizedPlayer { ChampionKey = "86", Win = true },
                Enemies = { new NuzlolNormalizedEnemy { ChampionKey = "99", KillsByMe = 1 } },
            };

            var outcome = NuzlolEngine.ApplyGame(run, game, new NuzlolContext { Catalog = Catalog(), Now = Now });

            var drop = Assert.Single(outcome.Toasts, t => t.Kind == "drop");
            Assert.Equal(shinyOdds == 1, drop.Shiny);
            Assert.Equal(shinyOdds == 1, drop.Title.StartsWith("✦ SHINY ! ", StringComparison.Ordinal));
            Assert.Equal(drop.Shiny, run.Champions.Single(c => c.Uid == drop.Uid).Shiny);
        }

        // Annie and Garen alive, Lux fallen; the shop open and gold enough for any egg.
        private static NuzlolRunState EggRun()
        {
            NuzlolChampion Champion(string uid, string key, string name, string status) => new NuzlolChampion
            {
                Uid = uid,
                ChampionId = name,
                Key = key,
                Name = name,
                Status = status,
                Level = 1,
                Build = "AP",
                Kit = new NuzlolKit { Items = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 }, Keystone = 8112, From = "opgg", Recorded = true },
            };

            var run = new NuzlolRunState
            {
                Id = 1,
                PlayerId = 7,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Rules = NuzlolRuleBook.DefaultRules(),
                Version = NuzlolEngine.CurrentVersion,
                Upgrades = new List<string> { "pc-free" },
                Gold = 5000,
                ValidGames = 12,
                Seq = 3,
                Champions = new List<NuzlolChampion>
                {
                    Champion("c1", NuzlolTestData.Annie, "Annie", "alive"),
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
                new DataDragonChampion { Id = "Annie", Key = NuzlolTestData.Annie, Name = "Annie" },
                new DataDragonChampion { Id = "Garen", Key = "86", Name = "Garen" },
                new DataDragonChampion { Id = "Lux", Key = "99", Name = "Lux" },
                new DataDragonChampion { Id = "Ahri", Key = "103", Name = "Ahri" },
                new DataDragonChampion { Id = "Darius", Key = "122", Name = "Darius" },
                new DataDragonChampion { Id = "Braum", Key = "201", Name = "Braum" },
            },
        };

        // Annie mid without a region; Garen top from Demacia; Lux mid from Demacia; Ahri mid; Darius top; Braum support.
        private static NuzlolTraits Traits() => new NuzlolTraits
        {
            Roles = new Dictionary<string, string> { [NuzlolTestData.Annie] = "MID", ["86"] = "TOP", ["99"] = "MID", ["103"] = "MID", ["122"] = "TOP", ["201"] = "SUPPORT" },
            Regions = new Dictionary<string, string> { ["86"] = "demacia", ["99"] = "demacia", ["122"] = "noxus", ["201"] = "freljord" },
            RegionNames = new Dictionary<string, string> { ["demacia"] = "Demacia", ["noxus"] = "Noxus", ["freljord"] = "Freljord" },
        };
    }
}
