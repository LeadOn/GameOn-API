// <copyright file="PokelolMigrationTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolLeaderboard;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Domain;
    using GameOn.External.DataDragon.Models;
    using Xunit;

    /// <summary>
    /// Admin migration of an existing run to a newer rules version (<see cref="PokelolEngine.UpgradeVersion"/>).
    /// </summary>
    public class PokelolMigrationTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 29, 21, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Upgrading a v5 run to v6 aligns its rules, rescales gold from its counted games, initializes champion HP,
        /// anchors pace counters, ranks the run back in the leaderboard and applies v6 combat on the next game.
        /// </summary>
        [Fact]
        public void UpgradeV5ToV6AdaptsRulesGoldHpCountersAndRanksInLeaderboard()
        {
            var run = MakeV5Run();
            run.ValidGames = 24;
            run.Gold = 1000;
            run.TeamChanges = 1;
            run.TeamChangesOn = default;

            // Counted games under v5:
            // Game 1: win, 5 kills, MVP, streak 1 -> old = 100 + 50 + 50 = 200; v6 = 50 + 50 = 100
            // Game 2: loss, 3 kills, streak 0     -> old = 25 + 30 = 55;        v6 = 25
            // Game 3: win, 5 kills, streak 3      -> old = 100 + 50 (+50 streak) = 200; v6 = 50 (+20 streak) = 70
            // Total old = 455, total v6 = 195 -> ratio = 195 / 455 -> 1000 * 195 / 455 = 428.6 -> 429
            run.Games = new List<PokelolGameRecord>
            {
                new PokelolGameRecord { No = 1, Valid = true, Win = true, Kills = 5, Mvp = true, Streak = 1, Gold = 200 },
                new PokelolGameRecord { No = 2, Valid = true, Win = false, Kills = 3, Mvp = false, Streak = 0, Gold = 55 },
                new PokelolGameRecord { No = 3, Valid = true, Win = true, Kills = 5, Mvp = false, Streak = 3, Gold = 150 },
            };

            var ctx = Context();
            var changes = PokelolEngine.UpgradeVersion(run, PokelolEngine.RulesV6, ctx, "Migration vers v6");

            Assert.Equal(PokelolEngine.RulesV6, run.Version);
            Assert.False(PokelolEngine.IsOutdated(run));
            Assert.Equal(50, run.Rules.WinGold);
            Assert.Equal(25, run.Rules.LossGold);
            Assert.Equal(0, run.Rules.KillGold);
            Assert.Equal(50, run.Rules.MvpGold);
            Assert.Equal(250, run.Rules.ShinyOdds);
            Assert.Equal(3, run.Rules.RestGames);
            Assert.Equal(10, run.Rules.PcAccessMin);
            Assert.Equal(25, run.Rules.PcAccessMax);
            Assert.Equal(PokelolRuleBook.RulesRevision, run.Rules.Revision);
            Assert.Equal(100, run.Rules.Prices["potion"]);
            Assert.Equal(750, run.Rules.Prices["revive"]);

            Assert.Equal(429, run.Gold);
            Assert.Equal(50, run.Champions.Single(c => c.Uid == "c1").Hp);
            Assert.Equal(0, run.Champions.Single(c => c.Uid == "c2").Hp);
            Assert.Null(run.Champions.Single(c => c.Uid == "c3").Hp);

            Assert.Equal(24, run.LastCenter);
            Assert.Equal(24, run.LastDaycare);
            Assert.Equal(24, run.LastPcAccess);
            Assert.InRange(PokelolEngine.CenterIn(run)!.Value, 12, 18);
            Assert.InRange(PokelolEngine.DaycareIn(run)!.Value, 15, 25);
            Assert.Equal(Now, run.TeamChangesOn);

            var log = Assert.Single(run.Journal, j => j.Type == "admin");
            Assert.Contains("v5 vers v6", log.Text);
            Assert.Contains("Migration vers v6", log.Text);
            Assert.NotEmpty(changes);

            // The upgraded run ranks with a position ahead of a non-upgraded v5 run.
            var outdated = MakeV5Run();
            outdated.Id = 2;
            outdated.PlayerId = 2;
            outdated.ValidGames = 40;
            var board = GetPokelolLeaderboardQueryHandler.Rank(new[]
            {
                PokelolRunViews.Card(run, new Player { Id = 1, Nickname = "Migrated" }, Now),
                PokelolRunViews.Card(outdated, new Player { Id = 2, Nickname = "Old" }, Now),
            });
            Assert.Equal(1, board[0].Player.Id);
            Assert.Equal(1, board[0].Position);
            Assert.Equal(2, board[1].Player.Id);
            Assert.Null(board[1].Position);

            // Next game applies v6 rules: a defeat costs HP instead of killing the champion outright.
            run.Rules.CheckBuild = false;
            run.Rules.CriticalChance = 0;
            run.Rules.DodgeChance = 0;
            run.Rules.AilmentChance = 0;
            run.Rules.FreezeChance = 0;
            run.Rules.EventChance = 0;
            run.Rules.RocketChance = 0;
            run.Rules.WeatherChances = new Dictionary<string, int>();
            var game = new PokelolNormalizedGame
            {
                GameId = "g100",
                MatchId = "EUW1_100",
                QueueId = 420,
                EndedOn = Now.AddMinutes(30),
                Duration = 1800,
                Me = new PokelolNormalizedPlayer { ChampionKey = "1", Win = false, Deaths = 2 },
            };
            ctx.Now = Now.AddMinutes(30);
            var outcome = PokelolEngine.ApplyGame(run, game, ctx);
            Assert.NotNull(outcome.Game?.Wounds);
            Assert.Equal("alive", run.Champions.Single(c => c.Uid == "c1").Status);
            Assert.Equal(50 - (2 * 2 * 3), run.Champions.Single(c => c.Uid == "c1").Hp);
        }

        /// <summary>
        /// When a run has no counted games yet, gold rescaling falls back to the WinGold ratio (50 / 100 = 0.5).
        /// </summary>
        [Fact]
        public void UpgradeV5ToV6WithNoCountedGamesUsesWinGoldFallbackRatio()
        {
            var run = MakeV5Run();
            run.Gold = 200;

            PokelolEngine.UpgradeVersion(run, PokelolEngine.RulesV6, Context());

            Assert.Equal(100, run.Gold);
        }

        /// <summary>
        /// Incubating eggs from v5 are converted to v6 parent goals, with living parents keeping their pool and dead
        /// parents marked lost.
        /// </summary>
        [Fact]
        public void UpgradeV5ToV6ConvertsIncubatingEggsToParentGoals()
        {
            var run = MakeV5Run();
            run.Eggs.Add(new PokelolEgg
            {
                Id = "e1",
                Rarity = "rare",
                Name = "Œuf croisé",
                Status = "incubating",
                CreatedOn = Now.AddDays(-2),
                Parents = new List<PokelolEggParent>
                {
                    new PokelolEggParent { Uid = "c1", Key = "1", Name = "Annie", Role = "MID", Region = "noxus", RegionName = "Noxus" },
                    new PokelolEggParent { Uid = "c2", Key = "86", Name = "Garen", Role = "TOP", Region = "demacia", RegionName = "Demacia" },
                },
                Goals = new List<PokelolEggGoal>
                {
                    new PokelolEggGoal { Type = "wins", Target = 2, Progress = 1, Label = "2 victoires" },
                },
            });

            var changes = PokelolEngine.UpgradeVersion(run, PokelolEngine.RulesV6, Context());

            var egg = Assert.Single(run.Eggs);
            Assert.Equal("incubating", egg.Status);
            Assert.Equal(Now, egg.CreatedOn);
            Assert.Equal(2, egg.Goals.Count);
            Assert.All(egg.Goals, g => Assert.Equal("parent_win", g.Type));
            Assert.False(egg.Goals.Single(g => g.ParentUid == "c1").Lost);
            Assert.True(egg.Goals.Single(g => g.ParentUid == "c2").Lost);
            Assert.NotEmpty(egg.Parents.Single(p => p.Uid == "c1").Pool);
            Assert.Contains(changes, c => c.Contains("converti"));
        }

        /// <summary>
        /// An incubating egg whose parents are all already dead or gone hatches immediately on upgrade into v6.
        /// </summary>
        [Fact]
        public void UpgradeV5ToV6HatchesIncubatingEggWhenAllParentsAreUnavailable()
        {
            var run = MakeV5Run();
            run.Eggs.Add(new PokelolEgg
            {
                Id = "e1",
                Rarity = "common",
                Name = "Œuf mystère",
                Status = "incubating",
                CreatedOn = Now.AddDays(-2),
                Parents = new List<PokelolEggParent>
                {
                    new PokelolEggParent { Uid = "c2", Key = "86", Name = "Garen", Role = "TOP", Region = "demacia", RegionName = "Demacia" },
                },
                Goals = new List<PokelolEggGoal>
                {
                    new PokelolEggGoal { Type = "wins", Target = 2, Label = "2 victoires" },
                },
            });

            var countBefore = run.Champions.Count;
            var changes = PokelolEngine.UpgradeVersion(run, PokelolEngine.RulesV6, Context());

            Assert.Equal("hatched", run.Eggs.Single().Status);
            Assert.Equal(countBefore + 1, run.Champions.Count);
            Assert.Contains(changes, c => c.Contains("éclos"));
        }

        /// <summary>
        /// Upgrading from v4 clears second lives (PreEvolution) and replans a pre-v5 gold objective.
        /// </summary>
        [Fact]
        public void UpgradeV4ToV6ClearsPreEvolutionAndReplansGoldObjective()
        {
            var run = MakeV5Run();
            run.Version = PokelolEngine.RulesV4;
            run.Rules.Revision = 4;
            run.Champions[0].PreEvolution = new PokelolEvolution { SkinNum = 0, Build = "AP", Kit = new PokelolKit() };
            run.NextEvent = new PokelolGameEvent { Kind = "objective", Type = "kills", N = 8, Gold = 150, Reward = "gold", Label = "8 kills" };

            var changes = PokelolEngine.UpgradeVersion(run, PokelolEngine.RulesV6, Context());

            Assert.Null(run.Champions[0].PreEvolution);
            Assert.True(run.NextEvent is null || run.NextEvent.Reward != "gold");
            Assert.Contains(changes, c => c.Contains("deuxième vie"));
        }

        /// <summary>
        /// Same version, downgrade, unknown target, ended runs and overly long reasons are refused.
        /// </summary>
        /// <param name="scenario">Failure case.</param>
        [Theory]
        [InlineData("same")]
        [InlineData("downgrade")]
        [InlineData("unknown")]
        [InlineData("over")]
        [InlineData("abandoned")]
        [InlineData("reason-too-long")]
        public void UpgradeRefusesInvalidTargetsAndEndedRuns(string scenario)
        {
            var run = MakeV5Run();
            var target = PokelolEngine.RulesV6;
            string? reason = null;

            switch (scenario)
            {
                case "same":
                    target = PokelolEngine.RulesV5;
                    break;
                case "downgrade":
                    run.Version = PokelolEngine.RulesV6;
                    target = PokelolEngine.RulesV5;
                    break;
                case "unknown":
                    target = 99;
                    break;
                case "over":
                    run.Status = "over";
                    break;
                case "abandoned":
                    run.Status = "abandoned";
                    break;
                case "reason-too-long":
                    reason = new string('a', 201);
                    break;
            }

            Assert.Throws<PokelolEngineException>(() => PokelolEngine.UpgradeVersion(run, target, Context(), reason));
        }

        private static PokelolRunState MakeV5Run()
        {
            var rules = new PokelolRules
            {
                WinGold = 100,
                LossGold = 25,
                KillGold = 10,
                MvpGold = 50,
                ShinyOdds = 1000,
                RestGames = 2,
                PcAccessMin = 8,
                PcAccessMax = 14,
                EventChance = 25,
                Revision = 5,
                LeaveChances = new List<int> { 10, 20, 50 },
                KillDropStep = 1,
                SupportAssistDrops = true,
                UnownedHalfDecay = true,
                Prices = new Dictionary<string, int>
                {
                    ["revive"] = 2000,
                    ["treat"] = 150,
                    ["bond"] = 350,
                    ["obey"] = 200,
                    ["teamTicket"] = 250,
                    ["reroll"] = 300,
                    ["slot"] = 1200,
                    ["egg_common"] = 300,
                    ["egg_rare"] = 700,
                    ["egg_legend"] = 1500,
                },
            };

            return new PokelolRunState
            {
                Id = 62,
                PlayerId = 1,
                Number = 3,
                Mode = "solo",
                Status = "active",
                Version = PokelolEngine.RulesV5,
                Rules = rules,
                Seq = 3,
                Upgrades = new List<string> { "pc-free" },
                Champions = new List<PokelolChampion>
                {
                    new PokelolChampion { Uid = "c1", Key = "1", ChampionId = "Annie", Name = "Annie", Status = "alive", Level = 3, Build = "AP", Kit = new PokelolKit { Recorded = true } },
                    new PokelolChampion { Uid = "c2", Key = "86", ChampionId = "Garen", Name = "Garen", Status = "dead", Level = 2, Build = "Bruiser", Kit = new PokelolKit { Recorded = true } },
                    new PokelolChampion { Uid = "c3", Key = "99", ChampionId = "Lux", Name = "Lux", Status = "gone", Level = 1, Build = "AP", Kit = new PokelolKit { Recorded = true } },
                },
                Team = new List<string> { "c1" },
            };
        }

        private static PokelolContext Context() => new PokelolContext
        {
            Catalog = new DataDragonCatalog
            {
                Version = "test",
                Items = PokelolTestData.Catalog.Items,
                Champions = new[]
                {
                    ("Annie", "1"),
                    ("Garen", "86"),
                    ("Lux", "99"),
                    ("Ahri", "103"),
                    ("Darius", "122"),
                }.Select(c => new DataDragonChampion
                {
                    Id = c.Item1,
                    Key = c.Item2,
                    Name = c.Item1,
                    Skins = new List<DataDragonSkin> { new DataDragonSkin { Num = 0, Name = "default" } },
                }).ToList(),
            },
            Traits = new PokelolTraits
            {
                Roles = new Dictionary<string, string>
                {
                    ["1"] = "MID",
                    ["86"] = "TOP",
                    ["99"] = "MID",
                    ["103"] = "MID",
                    ["122"] = "TOP",
                },
                Regions = new Dictionary<string, string>
                {
                    ["1"] = "noxus",
                    ["86"] = "demacia",
                    ["99"] = "demacia",
                    ["103"] = "ionia",
                    ["122"] = "noxus",
                },
                RegionNames = new Dictionary<string, string>
                {
                    ["noxus"] = "Noxus",
                    ["demacia"] = "Demacia",
                    ["ionia"] = "Ionia",
                },
            },
            Now = Now,
            Rng = new Random(7),
        };
    }
}
