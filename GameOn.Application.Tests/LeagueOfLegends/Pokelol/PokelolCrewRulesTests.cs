// <copyright file="PokelolCrewRulesTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using Xunit;

    /// <summary>
    /// The crew's rules of 2026-12-12: affinity up to 3, sad from 6 games at 0 affinity and a growing chance to leave
    /// after, drops more likely on each takedown and on a support's assists, and the leaderboard score; those of
    /// 2026-12-13: a new champion at 0 affinity, the team in the player's order, double XP and gold objectives back but
    /// rare. Runs started before keep their own rules.
    /// </summary>
    public class PokelolCrewRulesTests
    {
        /// <summary>
        /// A run about to start gets the new rules, an admin's defaults saved before included; rules saved since stay as
        /// they are, and a run's stored rules without the new fields read them as absent.
        /// </summary>
        [Fact]
        public void OnlyANewRunGetsTheNewRules()
        {
            var fresh = PokelolRuleBook.DefaultRules();
            Assert.Equal(3, fresh.ObedienceLimit);
            Assert.Equal(6, fresh.NeglectAfter);
            Assert.Equal(10, fresh.LeaveAfter);
            Assert.Equal(new List<int> { 10, 20, 50 }, fresh.LeaveChances);
            Assert.Equal(1, fresh.KillDropStep);
            Assert.True(fresh.SupportAssistDrops);
            Assert.True(fresh.UnownedHalfDecay);

            var saved = PokelolRuleBook.FillNewRules(new PokelolRules { ObedienceLimit = 5, NeglectAfter = 4 });
            Assert.Equal((3, 6), (saved.ObedienceLimit, saved.NeglectAfter));
            Assert.Equal(new List<int> { 10, 20, 50 }, saved.LeaveChances);

            var chosen = PokelolRuleBook.FillNewRules(new PokelolRules { ObedienceLimit = 7, NeglectAfter = 2, LeaveChances = new List<int>(), KillDropStep = 0, SupportAssistDrops = false });
            Assert.Equal((7, 2, 0d, false), (chosen.ObedienceLimit, chosen.NeglectAfter, chosen.KillDropStep!.Value, chosen.SupportAssistDrops!.Value));
            Assert.Empty(chosen.LeaveChances!);

            var stored = PokelolJson.ReadOrDefault<PokelolRules>("{\"obedienceLimit\":5,\"neglectAfter\":4,\"killDropChance\":2}")!;
            Assert.Null(stored.LeaveChances);
            Assert.Null(stored.KillDropStep);
            Assert.Null(stored.SupportAssistDrops);
            Assert.Null(stored.UnownedHalfDecay);
            Assert.Equal(2, PokelolRuleBook.KillDropChanceAt(stored, 5));
            Assert.Equal(0, PokelolRuleBook.LeaveChanceAt(stored, 8));
        }

        /// <summary>
        /// Each takedown on the same champion adds one point to the drop chance; a support rolls its assists after its
        /// kills, nobody else does.
        /// </summary>
        [Fact]
        public void TakedownsRollForTheDrop()
        {
            var rules = PokelolRuleBook.DefaultRules();
            Assert.Equal(2, PokelolRuleBook.KillDropChanceAt(rules, 1));
            Assert.Equal(4, PokelolRuleBook.KillDropChanceAt(rules, 3));
            rules.KillDropChance = 99;
            Assert.Equal(100, PokelolRuleBook.KillDropChanceAt(rules, 5));

            Assert.Equal(5, PokelolRuleBook.DropRolls(rules, 2, 3, "UTILITY"));
            Assert.Equal(2, PokelolRuleBook.DropRolls(rules, 2, 3, "BOTTOM"));
            Assert.Equal(2, PokelolRuleBook.DropRolls(rules, 2, 3, null));
            Assert.Equal(50, PokelolRuleBook.DropRolls(rules, 40, 40, "utility"));

            rules.SupportAssistDrops = null;
            Assert.Equal(2, PokelolRuleBook.DropRolls(rules, 2, 3, "UTILITY"));
        }

        /// <summary>
        /// Sad at six games at 0 affinity, then 10 %, 20 % and 50 % of leaving at the seventh, eighth and ninth, gone at
        /// the tenth; the warning says what the next game risks.
        /// </summary>
        [Fact]
        public void ASadChampionMayLeaveBeforeTheTenth()
        {
            var rules = PokelolRuleBook.DefaultRules();
            Assert.Equal(new[] { 0, 0, 10, 20, 50, 100 }, new[] { 5, 6, 7, 8, 9, 10 }.Select(i => PokelolRuleBook.LeaveChanceAt(rules, i)));

            var (run, annie) = SadRun(rules);
            annie.Idle = 6;
            Assert.Equal("TRISTE · 10 % DE DÉPART", PokelolRuleBook.LeaveRisks(run, annie).Single().Short);
            annie.Idle = 8;
            Assert.Equal("critical", PokelolRuleBook.LeaveRisks(run, annie).Single().Level);
            annie.Idle = 9;
            Assert.Equal("TRISTE · PART À LA PROCHAINE", PokelolRuleBook.LeaveRisks(run, annie).Single().Short);
        }

        /// <summary>
        /// The schedule applies at the end of each game: a sure chance at the seventh game makes the champion leave then,
        /// a zero one keeps it until the tenth.
        /// </summary>
        /// <param name="chance">The chance of the seventh to ninth games.</param>
        /// <param name="goneAt">The game at 0 affinity it leaves at.</param>
        [Theory]
        [InlineData(100, 7)]
        [InlineData(0, 10)]
        public void TheGamesAtZeroAffinityDecide(int chance, int goneAt)
        {
            var rules = PokelolRuleBook.DefaultRules();
            rules.ObedienceLimit = 0;
            rules.LeaveChances = new List<int> { chance };
            var (run, annie) = SadRun(rules);

            var played = 0;
            while (annie.Status == "alive" && played < 20)
            {
                PokelolEngine.ApplyGame(run, Game(run), new PokelolContext { Catalog = PokelolTestData.Catalog, Now = DateTime.UtcNow });
                played++;
                Assert.Equal(annie.Idle >= 6, annie.Sad || annie.Status != "alive");
            }

            Assert.Equal("gone", annie.Status);
            Assert.Equal(goneAt, played);
        }

        /// <summary>
        /// A champion the player does not own loses one affinity point every other game, in the team as on the PC; an
        /// owned one, or any when the owned champions are unknown or the run's rules predate it, one a game.
        /// </summary>
        /// <param name="owned">Keys of the champions owned, comma-separated; null when unknown.</param>
        /// <param name="halfRule">The run's <see cref="PokelolRules.UnownedHalfDecay"/>.</param>
        /// <param name="expected">Annie's affinity after each of four games without her, comma-separated.</param>
        [Theory]
        [InlineData("86", true, "4,3,3,2")]
        [InlineData("86,1", true, "3,2,1,0")]
        [InlineData(null, true, "3,2,1,0")]
        [InlineData("86", null, "3,2,1,0")]
        public void AnUnownedChampionCoolsDownHalfAsFast(string? owned, bool? halfRule, string expected)
        {
            foreach (var onPc in new[] { false, true })
            {
                var rules = PokelolRuleBook.DefaultRules();
                rules.ObedienceLimit = 0;
                rules.UnownedHalfDecay = halfRule;
                var (run, annie) = SadRun(rules);
                annie.Affinity = 4;
                if (onPc)
                {
                    run.Team.Remove(annie.Uid);
                    run.Pc.Add(annie.Uid);
                }

                var ctx = new PokelolContext { Catalog = PokelolTestData.Catalog, Now = DateTime.UtcNow, OwnedChampions = owned?.Split(',').ToHashSet() };
                var seen = new List<int>();
                for (var i = 0; i < 4; i++)
                {
                    PokelolEngine.ApplyGame(run, Game(run), ctx);
                    seen.Add(annie.Affinity);
                }

                Assert.Equal(expected, string.Join(",", seen));
                Assert.Equal(0, annie.Idle);
            }
        }

        /// <summary>
        /// The half point lost is forgotten once the champion is played, or once it is owned again.
        /// </summary>
        [Fact]
        public void TheHalfPointIsForgottenOncePlayedOrOwned()
        {
            var rules = PokelolRuleBook.DefaultRules();
            var annie = new PokelolChampion { Key = PokelolTestData.Annie, Affinity = 2 };
            var none = new HashSet<string>();

            PokelolRuleBook.Decay(rules, annie, none);
            Assert.Equal((2, true), (annie.Affinity, annie.HalfDecay));
            PokelolRuleBook.Decay(rules, annie, new HashSet<string> { PokelolTestData.Annie });
            Assert.Equal((1, false), (annie.Affinity, annie.HalfDecay));
            PokelolRuleBook.Decay(rules, annie, none);
            PokelolRuleBook.Decay(rules, annie, none);
            Assert.Equal((0, false), (annie.Affinity, annie.HalfDecay));
            PokelolRuleBook.Decay(rules, annie, none);
            Assert.Equal((0, false), (annie.Affinity, annie.HalfDecay));
        }

        /// <summary>
        /// A game that is not a capture game rarely carries an event: about one in ten, a double XP or a gold objective,
        /// and none when an admin sets the chance to 0.
        /// </summary>
        [Fact]
        public void EventsAreRare()
        {
            var rules = PokelolRuleBook.DefaultRules();
            var rng = new Random(1);
            var drawn = Enumerable.Range(0, 2000).Select(_ => PokelolRuleBook.DrawEvent(rules, rng.NextDouble)).ToList();

            Assert.InRange(drawn.Count(e => e is not null), 140, 260);
            Assert.Contains(drawn, e => e?.Kind == "doubleXp");
            Assert.Contains(drawn, e => e is { Kind: "objective", Gold: > 0 } && e.Label.Length > 0);

            rules.EventChance = 0;
            Assert.Null(PokelolRuleBook.DrawEvent(rules, () => 0));
        }

        /// <summary>
        /// A win in a double XP game is two levels; an objective met pays its gold on top of the game's.
        /// </summary>
        [Fact]
        public void ADoubleXpWinIsTwoLevelsAndAnObjectivePaysGold()
        {
            var rules = PokelolRuleBook.DefaultRules();
            rules.ObedienceLimit = 0;
            var (run, _) = SadRun(rules);
            var ctx = new PokelolContext { Catalog = PokelolTestData.Catalog, Now = DateTime.UtcNow };
            run.ValidGames = rules.PlacementGames;
            run.NextEvent = new PokelolGameEvent { Kind = "doubleXp", Label = "Double XP" };

            PokelolEngine.ApplyGame(run, Game(run), ctx);
            Assert.Equal(2, run.Games.Last().Xp);

            run.NextEvent = new PokelolGameEvent { Kind = "objective", Type = "fast", N = 35, Gold = 150, Label = "Gagne en moins de 35 minutes" };
            var gold = run.Gold;
            PokelolEngine.ApplyGame(run, Game(run), ctx);

            var rec = run.Games.Last();
            Assert.True(rec.Event!.Done);
            Assert.Equal(rules.WinGold + 150, run.Gold - gold);
        }

        /// <summary>
        /// One point per game survived, times the queue (normal 1, Flex 1.5, Solo/Duo 2), times the average elo (Iron 1,
        /// 0.5 more per tier).
        /// </summary>
        [Fact]
        public void TheScoreWeighsSurvivalByQueueAndElo()
        {
            PokelolRunState Played(string mode, int abs, string tier) => new PokelolRunState
            {
                Mode = mode,
                Status = "active",
                ValidGames = 10,
                Games = Enumerable.Range(1, 10).Select(i => new PokelolGameRecord { No = i, Valid = true, AbsAfter = abs, RankAfter = new PokelolRank { Tier = tier, Division = "I" } }).ToList(),
            };

            var gold = PokelolRunViews.Summary(Played("solo", 1350, "GOLD"), DateTime.UtcNow);
            Assert.Equal((2d, 2.5, 50d), (gold.QueueFactor, gold.EloFactor, gold.Score));

            var iron = PokelolRunViews.Summary(Played("flex", 120, "IRON"), DateTime.UtcNow);
            Assert.Equal(15, iron.Score);

            var normal = PokelolRunViews.Summary(Played("normal", 2000, "PLATINUM"), DateTime.UtcNow);
            Assert.Equal((1d, 1d, 10d), (normal.QueueFactor, normal.EloFactor, normal.Score));

            // Master and above read as Master in absolute LP: the tiers the games ended in tell the apex apart.
            Assert.Equal(4.5, PokelolRuleBook.EloFactor(2900, new[] { "MASTER", "MASTER" }));
            Assert.Equal(5.5, PokelolRuleBook.EloFactor(3400, new[] { "CHALLENGER", "CHALLENGER", "GRANDMASTER", "CHALLENGER" }));
            Assert.Equal(1, PokelolRuleBook.EloFactor(null, Array.Empty<string?>()));
        }

        /// <summary>
        /// A new champion starts at 0 affinity (2026-12-13): an admin's defaults saved before get it once, a choice made
        /// since stays, a run's stored rules keep theirs.
        /// </summary>
        [Fact]
        public void ANewChampionStartsAtZeroAffinity()
        {
            Assert.Equal(0, PokelolRuleBook.DefaultRules().AffinityStart);

            var saved = PokelolRuleBook.FillNewRules(new PokelolRules { AffinityStart = 1, LeaveChances = new List<int>() });
            Assert.Equal((0, PokelolRuleBook.RulesRevision), (saved.AffinityStart, saved.Revision!.Value));

            var chosen = PokelolRuleBook.FillNewRules(new PokelolRules { AffinityStart = 2, Revision = PokelolRuleBook.RulesRevision });
            Assert.Equal(2, chosen.AffinityStart);

            var stored = PokelolJson.ReadOrDefault<PokelolRules>("{\"affinityStart\":1}")!;
            Assert.Equal(1, stored.AffinityStart);
        }

        /// <summary>
        /// The team and the PC take the player's order, as long as it holds the same champions.
        /// </summary>
        [Fact]
        public void TheTeamTakesThePlayersOrder()
        {
            var run = new PokelolRunState { Team = new List<string> { "a", "b", "c" }, Pc = new List<string> { "d", "e" } };

            PokelolEngine.OrderChampions(run, "team", new List<string> { "c", "a", "b" });
            PokelolEngine.OrderChampions(run, "pc", new List<string> { "e", "d" });
            Assert.Equal(new List<string> { "c", "a", "b" }, run.Team);
            Assert.Equal(new List<string> { "e", "d" }, run.Pc);

            Assert.Throws<PokelolEngineException>(() => PokelolEngine.OrderChampions(run, "team", new List<string> { "c", "a" }));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.OrderChampions(run, "team", new List<string> { "c", "a", "d" }));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.OrderChampions(run, "team", new List<string> { "c", "c", "a" }));
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.OrderChampions(run, "bag", new List<string>()));
            Assert.Equal(new List<string> { "c", "a", "b" }, run.Team);
        }

        // Annie at 0 affinity, outside the team's play: Garen is played every game.
        private static (PokelolRunState Run, PokelolChampion Annie) SadRun(PokelolRules rules)
        {
            PokelolChampion Champion(string uid, string key, string name, int affinity) => new PokelolChampion
            {
                Uid = uid,
                ChampionId = name,
                Key = key,
                Name = name,
                Level = 1,
                Build = "AP",
                Affinity = affinity,
                Kit = new PokelolKit { Items = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 }, Keystone = 8112, From = "opgg", Recorded = true },
            };

            var annie = Champion("c1", PokelolTestData.Annie, "Annie", 0);
            var garen = Champion("c2", "86", "Garen", 1);
            var run = new PokelolRunState
            {
                Id = 1,
                PlayerId = 7,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Rules = rules,
                Version = PokelolEngine.CurrentVersion,
                Upgrades = new List<string> { "pc-free" },
                Champions = new List<PokelolChampion> { annie, garen },
                Team = new List<string> { annie.Uid, garen.Uid },
            };
            run.Rules.CheckBuild = false;
            return (run, annie);
        }

        private static PokelolNormalizedGame Game(PokelolRunState run) => new PokelolNormalizedGame
        {
            GameId = $"EUW1_{run.Games.Count + 1}",
            MatchId = $"EUW1_{run.Games.Count + 1}",
            QueueId = 420,
            EndedOn = DateTime.UtcNow,
            Duration = 1800,
            Me = new PokelolNormalizedPlayer { ChampionKey = "86", Win = true },
        };
    }
}
