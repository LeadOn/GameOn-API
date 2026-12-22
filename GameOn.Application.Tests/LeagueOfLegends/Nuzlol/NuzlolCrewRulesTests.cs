// <copyright file="NuzlolCrewRulesTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Nuzlol
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using Xunit;

    /// <summary>
    /// The crew's rules of 2026-12-12: affinity up to 3, sad from 6 games at 0 affinity and a growing chance to leave
    /// after, drops more likely on each takedown and on a support's assists, and the leaderboard score; those of
    /// 2026-12-13: a new champion at 0 affinity, the team in the player's order, double XP and gold objectives back but
    /// rare. Runs started before keep their own rules. Since 2026-12-14 a ranked game counts as soon as it is imported,
    /// its LP following once Riot gives them.
    /// </summary>
    public class NuzlolCrewRulesTests
    {
        /// <summary>
        /// A run about to start gets the new rules, an admin's defaults saved before included; rules saved since stay as
        /// they are, and a run's stored rules without the new fields read them as absent.
        /// </summary>
        [Fact]
        public void OnlyANewRunGetsTheNewRules()
        {
            var fresh = NuzlolRuleBook.DefaultRules();
            Assert.Equal(3, fresh.ObedienceLimit);
            Assert.Equal(6, fresh.NeglectAfter);
            Assert.Equal(10, fresh.LeaveAfter);
            Assert.Equal(new List<int> { 10, 20, 50 }, fresh.LeaveChances);
            Assert.Equal(1, fresh.KillDropStep);
            Assert.True(fresh.SupportAssistDrops);
            Assert.True(fresh.UnownedHalfDecay);

            var saved = NuzlolRuleBook.FillNewRules(new NuzlolRules { ObedienceLimit = 5, NeglectAfter = 4 });
            Assert.Equal((3, 6), (saved.ObedienceLimit, saved.NeglectAfter));
            Assert.Equal(new List<int> { 10, 20, 50 }, saved.LeaveChances);

            var chosen = NuzlolRuleBook.FillNewRules(new NuzlolRules { ObedienceLimit = 7, NeglectAfter = 2, LeaveChances = new List<int>(), KillDropStep = 0, SupportAssistDrops = false });
            Assert.Equal((7, 2, 0d, false), (chosen.ObedienceLimit, chosen.NeglectAfter, chosen.KillDropStep!.Value, chosen.SupportAssistDrops!.Value));
            Assert.Empty(chosen.LeaveChances!);

            var stored = NuzlolJson.ReadOrDefault<NuzlolRules>("{\"obedienceLimit\":5,\"neglectAfter\":4,\"killDropChance\":2}")!;
            Assert.Null(stored.LeaveChances);
            Assert.Null(stored.KillDropStep);
            Assert.Null(stored.SupportAssistDrops);
            Assert.Null(stored.UnownedHalfDecay);
            Assert.Equal(2, NuzlolRuleBook.KillDropChanceAt(stored, 5));
            Assert.Equal(0, NuzlolRuleBook.LeaveChanceAt(stored, 8));
        }

        /// <summary>
        /// Each takedown on the same champion adds one point to the drop chance; a support rolls its assists after its
        /// kills, nobody else does.
        /// </summary>
        [Fact]
        public void TakedownsRollForTheDrop()
        {
            var rules = NuzlolRuleBook.DefaultRules();
            Assert.Equal(2, NuzlolRuleBook.KillDropChanceAt(rules, 1));
            Assert.Equal(4, NuzlolRuleBook.KillDropChanceAt(rules, 3));
            rules.KillDropChance = 99;
            Assert.Equal(100, NuzlolRuleBook.KillDropChanceAt(rules, 5));

            Assert.Equal(5, NuzlolRuleBook.DropRolls(rules, 2, 3, "UTILITY"));
            Assert.Equal(2, NuzlolRuleBook.DropRolls(rules, 2, 3, "BOTTOM"));
            Assert.Equal(2, NuzlolRuleBook.DropRolls(rules, 2, 3, null));
            Assert.Equal(50, NuzlolRuleBook.DropRolls(rules, 40, 40, "utility"));

            rules.SupportAssistDrops = null;
            Assert.Equal(2, NuzlolRuleBook.DropRolls(rules, 2, 3, "UTILITY"));
        }

        /// <summary>
        /// Sad at six games at 0 affinity, then 10 %, 20 % and 50 % of leaving at the seventh, eighth and ninth, gone at
        /// the tenth; the warning says what the next game risks.
        /// </summary>
        [Fact]
        public void ASadChampionMayLeaveBeforeTheTenth()
        {
            var rules = NuzlolRuleBook.DefaultRules();
            Assert.Equal(new[] { 0, 0, 10, 20, 50, 100 }, new[] { 5, 6, 7, 8, 9, 10 }.Select(i => NuzlolRuleBook.LeaveChanceAt(rules, i)));

            var (run, annie) = SadRun(rules);
            annie.Idle = 6;
            Assert.Equal("Triste · 10 % de départ", NuzlolRuleBook.LeaveRisks(run, annie).Single().Short);
            annie.Idle = 8;
            Assert.Equal("critical", NuzlolRuleBook.LeaveRisks(run, annie).Single().Level);
            annie.Idle = 9;
            Assert.Equal("Triste · part à la prochaine", NuzlolRuleBook.LeaveRisks(run, annie).Single().Short);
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
            var rules = NuzlolRuleBook.DefaultRules();
            rules.ObedienceLimit = 0;
            rules.LeaveChances = new List<int> { chance };
            var (run, annie) = SadRun(rules);

            var played = 0;
            while (annie.Status == "alive" && played < 20)
            {
                NuzlolEngine.ApplyGame(run, Game(run), new NuzlolContext { Catalog = NuzlolTestData.Catalog, Now = DateTime.UtcNow });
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
        /// <param name="halfRule">The run's <see cref="NuzlolRules.UnownedHalfDecay"/>.</param>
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
                var rules = NuzlolRuleBook.DefaultRules();
                rules.ObedienceLimit = 0;
                rules.UnownedHalfDecay = halfRule;
                var (run, annie) = SadRun(rules);
                annie.Affinity = 4;
                if (onPc)
                {
                    run.Team.Remove(annie.Uid);
                    run.Pc.Add(annie.Uid);
                }

                var ctx = new NuzlolContext { Catalog = NuzlolTestData.Catalog, Now = DateTime.UtcNow, OwnedChampions = owned?.Split(',').ToHashSet() };
                var seen = new List<int>();
                for (var i = 0; i < 4; i++)
                {
                    NuzlolEngine.ApplyGame(run, Game(run), ctx);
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
            var rules = NuzlolRuleBook.DefaultRules();
            var annie = new NuzlolChampion { Key = NuzlolTestData.Annie, Affinity = 2 };
            var none = new HashSet<string>();

            NuzlolRuleBook.Decay(rules, annie, none);
            Assert.Equal((2, true), (annie.Affinity, annie.HalfDecay));
            NuzlolRuleBook.Decay(rules, annie, new HashSet<string> { NuzlolTestData.Annie });
            Assert.Equal((1, false), (annie.Affinity, annie.HalfDecay));
            NuzlolRuleBook.Decay(rules, annie, none);
            NuzlolRuleBook.Decay(rules, annie, none);
            Assert.Equal((0, false), (annie.Affinity, annie.HalfDecay));
            NuzlolRuleBook.Decay(rules, annie, none);
            Assert.Equal((0, false), (annie.Affinity, annie.HalfDecay));
        }

        /// <summary>
        /// A game that is not a capture game carries an event about one time in four (a double XP or an objective, paid in
        /// gold before rules version 5), and none when an admin sets the chance to 0.
        /// </summary>
        [Fact]
        public void EventsComeBetweenTheCaptures()
        {
            var rules = NuzlolRuleBook.DefaultRules();
            var rng = new Random(1);
            var drawn = Enumerable.Range(0, 2000).Select(_ => NuzlolRuleBook.DrawEvent(rules, false, rng.NextDouble)).ToList();

            Assert.InRange(drawn.Count(e => e is not null), 420, 580);
            Assert.Contains(drawn, e => e?.Kind == "doubleXp");
            Assert.Contains(drawn, e => e is { Kind: "objective", Gold: > 0 } && e.Label.Length > 0);

            rules.EventChance = 0;
            Assert.Null(NuzlolRuleBook.DrawEvent(rules, false, () => 0));
        }

        /// <summary>
        /// A win in a double XP game is two levels; an objective met pays its gold on top of the game's.
        /// </summary>
        [Fact]
        public void ADoubleXpWinIsTwoLevelsAndAnObjectivePaysGold()
        {
            var rules = NuzlolRuleBook.DefaultRules();
            rules.ObedienceLimit = 0;
            var (run, _) = SadRun(rules);
            var ctx = new NuzlolContext { Catalog = NuzlolTestData.Catalog, Now = DateTime.UtcNow };
            run.ValidGames = rules.PlacementGames;
            run.NextEvent = new NuzlolGameEvent { Kind = "doubleXp", Label = "Double XP" };

            NuzlolEngine.ApplyGame(run, Game(run), ctx);
            Assert.Equal(2, run.Games.Last().Xp);

            run.NextEvent = new NuzlolGameEvent { Kind = "objective", Type = "fast", N = 35, Gold = 150, Label = "Gagne en moins de 35 minutes" };
            var gold = run.Gold;
            NuzlolEngine.ApplyGame(run, Game(run), ctx);

            var rec = run.Games.Last();
            Assert.True(rec.Event!.Done);
            Assert.Equal(rules.WinGold + 150, run.Gold - gold);
        }

        /// <summary>
        /// A ranked game whose LP Riot has not given counts at once (the win, its level); the rank, the champion's LP and
        /// the round they open follow when the LP are settled. A normal run's points never wait.
        /// </summary>
        [Fact]
        public void ARankedGameCountsAtOnceAndItsLpFollow()
        {
            var rules = NuzlolRuleBook.DefaultRules();
            rules.ObedienceLimit = 0;
            var (run, _) = SadRun(rules);
            var garen = run.Champions.Single(c => c.Uid == "c2");
            run.ValidGames = rules.PlacementGames;
            run.Rank = new NuzlolRank { Tier = "GOLD", Division = "IV", Lp = 50 };
            run.Rounds.Progress = rules.RoundEveryLP - 10;
            var ctx = new NuzlolContext { Catalog = NuzlolTestData.Catalog, Now = DateTime.UtcNow };

            var game = Game(run);
            game.LpPending = true;
            NuzlolEngine.ApplyGame(run, game, ctx);

            var rec = run.Games.Last();
            Assert.True(rec.Valid);
            Assert.True(rec.LpPending);
            Assert.Equal(1, rec.Xp);
            Assert.Equal(1, run.WinsTotal);
            Assert.Equal(50, run.Rank.Lp);
            Assert.Null(rec.LpDelta);
            Assert.Equal(0, run.Rounds.Pending);

            NuzlolEngine.SettleLp(run, rec, 25, new NuzlolRank { Tier = "GOLD", Division = "IV", Lp = 75 }, ctx.Now);
            Assert.False(rec.LpPending);
            Assert.Equal(25, rec.LpDelta);
            Assert.Equal(75, run.Rank.Lp);
            Assert.Equal(75, rec.RankAfter!.Lp);
            Assert.Equal(25, garen.Stats.Lp);
            Assert.Equal(1, run.Rounds.Pending);
            Assert.Equal("capture", run.NextEvent!.Kind);

            // Settled once: a second answer changes nothing.
            NuzlolEngine.SettleLp(run, rec, 40, new NuzlolRank { Tier = "GOLD", Division = "III", Lp = 15 }, ctx.Now);
            Assert.Equal(75, run.Rank.Lp);

            run.Mode = "normal";
            var normal = Game(run);
            normal.LpPending = true;
            NuzlolEngine.ApplyGame(run, normal, ctx);
            Assert.False(run.Games.Last().LpPending);
            Assert.NotNull(run.Games.Last().LpDelta);
        }

        /// <summary>
        /// Games awaiting their LP are settled in their order, each from the rank the one before left; a game whose LP never
        /// came leaves the rank where it was.
        /// </summary>
        [Fact]
        public void PendingGamesSettleInTheirOrder()
        {
            var rules = NuzlolRuleBook.DefaultRules();
            rules.ObedienceLimit = 0;
            var (run, _) = SadRun(rules);
            run.Rank = new NuzlolRank { Tier = "GOLD", Division = "I", Lp = 90 };
            var ctx = new NuzlolContext { Catalog = NuzlolTestData.Catalog, Now = DateTime.UtcNow };
            for (var i = 0; i < 2; i++)
            {
                var game = Game(run);
                game.LpPending = true;
                NuzlolEngine.ApplyGame(run, game, ctx);
            }

            var (first, second) = (run.Games[0], run.Games[1]);
            NuzlolEngine.SettleLp(run, first, 20, new NuzlolRank { Tier = "PLATINUM", Division = "IV", Lp = 10 }, ctx.Now);
            Assert.Equal("PLATINUM", first.RankUp);

            NuzlolEngine.SettleLp(run, second, null, null, ctx.Now);
            Assert.False(second.LpPending);
            Assert.Null(second.LpDelta);
            Assert.Equal("PLATINUM", run.Rank!.Tier);
            Assert.Equal(first.AbsAfter, second.AbsAfter);
        }

        /// <summary>
        /// One point per game survived, times the queue (normal 1, Flex 1.5, Solo/Duo 2), times the average elo (Iron 1,
        /// 0.5 more per tier).
        /// </summary>
        [Fact]
        public void TheScoreWeighsSurvivalByQueueAndElo()
        {
            NuzlolRunState Played(string mode, int abs, string tier) => new NuzlolRunState
            {
                Mode = mode,
                Status = "active",
                ValidGames = 10,
                Games = Enumerable.Range(1, 10).Select(i => new NuzlolGameRecord { No = i, Valid = true, AbsAfter = abs, RankAfter = new NuzlolRank { Tier = tier, Division = "I" } }).ToList(),
            };

            var gold = NuzlolRunViews.Summary(Played("solo", 1350, "GOLD"), DateTime.UtcNow);
            Assert.Equal((2d, 2.5, 50d), (gold.QueueFactor, gold.EloFactor, gold.Score));

            var iron = NuzlolRunViews.Summary(Played("flex", 120, "IRON"), DateTime.UtcNow);
            Assert.Equal(15, iron.Score);

            var normal = NuzlolRunViews.Summary(Played("normal", 2000, "PLATINUM"), DateTime.UtcNow);
            Assert.Equal((1d, 1d, 10d), (normal.QueueFactor, normal.EloFactor, normal.Score));

            // Master and above read as Master in absolute LP: the tiers the games ended in tell the apex apart.
            Assert.Equal(4.5, NuzlolRuleBook.EloFactor(2900, new[] { "MASTER", "MASTER" }));
            Assert.Equal(5.5, NuzlolRuleBook.EloFactor(3400, new[] { "CHALLENGER", "CHALLENGER", "GRANDMASTER", "CHALLENGER" }));
            Assert.Equal(1, NuzlolRuleBook.EloFactor(null, Array.Empty<string?>()));
        }

        /// <summary>
        /// A new champion starts at 0 affinity (2026-12-13): an admin's defaults saved before get it once, a choice made
        /// since stays, a run's stored rules keep theirs.
        /// </summary>
        [Fact]
        public void ANewChampionStartsAtZeroAffinity()
        {
            Assert.Equal(0, NuzlolRuleBook.DefaultRules().AffinityStart);

            var saved = NuzlolRuleBook.FillNewRules(new NuzlolRules { AffinityStart = 1, LeaveChances = new List<int>() });
            Assert.Equal((0, NuzlolRuleBook.RulesRevision), (saved.AffinityStart, saved.Revision!.Value));

            var chosen = NuzlolRuleBook.FillNewRules(new NuzlolRules { AffinityStart = 2, Revision = NuzlolRuleBook.RulesRevision });
            Assert.Equal(2, chosen.AffinityStart);

            var stored = NuzlolJson.ReadOrDefault<NuzlolRules>("{\"affinityStart\":1}")!;
            Assert.Equal(1, stored.AffinityStart);
        }

        /// <summary>
        /// The team and the PC take the player's order, as long as it holds the same champions.
        /// </summary>
        [Fact]
        public void TheTeamTakesThePlayersOrder()
        {
            var run = new NuzlolRunState { Team = new List<string> { "a", "b", "c" }, Pc = new List<string> { "d", "e" } };

            NuzlolEngine.OrderChampions(run, "team", new List<string> { "c", "a", "b" });
            NuzlolEngine.OrderChampions(run, "pc", new List<string> { "e", "d" });
            Assert.Equal(new List<string> { "c", "a", "b" }, run.Team);
            Assert.Equal(new List<string> { "e", "d" }, run.Pc);

            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.OrderChampions(run, "team", new List<string> { "c", "a" }));
            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.OrderChampions(run, "team", new List<string> { "c", "a", "d" }));
            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.OrderChampions(run, "team", new List<string> { "c", "c", "a" }));
            Assert.Throws<NuzlolEngineException>(() => NuzlolEngine.OrderChampions(run, "bag", new List<string>()));
            Assert.Equal(new List<string> { "c", "a", "b" }, run.Team);
        }

        // Annie at 0 affinity, outside the team's play: Garen is played every game.
        private static (NuzlolRunState Run, NuzlolChampion Annie) SadRun(NuzlolRules rules)
        {
            NuzlolChampion Champion(string uid, string key, string name, int affinity) => new NuzlolChampion
            {
                Uid = uid,
                ChampionId = name,
                Key = key,
                Name = name,
                Level = 1,
                Build = "AP",
                Affinity = affinity,
                Kit = new NuzlolKit { Items = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 }, Keystone = 8112, From = "opgg", Recorded = true },
            };

            var annie = Champion("c1", NuzlolTestData.Annie, "Annie", 0);
            var garen = Champion("c2", "86", "Garen", 1);
            var run = new NuzlolRunState
            {
                Id = 1,
                PlayerId = 7,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Rules = rules,
                Version = NuzlolEngine.CurrentVersion,
                Upgrades = new List<string> { "pc-free" },
                Champions = new List<NuzlolChampion> { annie, garen },
                Team = new List<string> { annie.Uid, garen.Uid },
            };
            run.Rules.CheckBuild = false;
            return (run, annie);
        }

        private static NuzlolNormalizedGame Game(NuzlolRunState run) => new NuzlolNormalizedGame
        {
            GameId = $"EUW1_{run.Games.Count + 1}",
            MatchId = $"EUW1_{run.Games.Count + 1}",
            QueueId = 420,
            EndedOn = DateTime.UtcNow,
            Duration = 1800,
            Me = new NuzlolNormalizedPlayer { ChampionKey = "86", Win = true },
        };
    }
}
