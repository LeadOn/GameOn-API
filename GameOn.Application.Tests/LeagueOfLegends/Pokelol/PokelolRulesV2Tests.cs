// <copyright file="PokelolRulesV2Tests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using Xunit;

    /// <summary>
    /// The rules of version 2: rests instead of whims, sadness counted to a certain leave, the whole rune page and
    /// the summoner spells imposed, items checked during the game, the defeat when the team falls, the end at
    /// Challenger, runs set aside. An older run keeps going without the stricter ones.
    /// </summary>
    public class PokelolRulesV2Tests
    {
        private const string Garen = "86";

        private static readonly List<int> AnnieItems = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 };

        private static readonly PokelolRunePage AnniePage = new PokelolRunePage
        {
            Keystone = 8112,
            Primary = 8100,
            Sub = 8200,
            Perks = new List<int> { 8112, 8126, 8140, 8105, 8224, 8233 },
            Shards = new List<int> { 5008, 5008, 5001 },
        };

        /// <summary>
        /// At the affinity limit a champion rests: a game with it does not count, and after two games without it,
        /// it is back one point under the limit.
        /// </summary>
        [Fact]
        public void TheLimitMeansTwoGamesOfRest()
        {
            var (run, annie, garen) = Run();
            annie.Affinity = run.Rules.ObedienceLimit - 1;

            Play(run, PokelolTestData.Annie, win: true);
            Assert.Equal(run.Rules.ObedienceLimit, annie.Affinity);
            Assert.Equal(2, annie.RestLeft);

            var refused = Play(run, PokelolTestData.Annie, win: true);
            Assert.False(refused.Valid);
            Assert.Contains("se repose", refused.InvalidReason);
            Assert.Equal(2, annie.RestLeft);

            Play(run, Garen, win: true);
            Assert.Equal(1, annie.RestLeft);
            Assert.Equal(run.Rules.ObedienceLimit, annie.Affinity);
            Play(run, Garen, win: true);
            Assert.Equal(0, annie.RestLeft);
            Assert.Equal(run.Rules.ObedienceLimit - 1, annie.Affinity);
            Assert.True(Play(run, PokelolTestData.Annie, win: true).Valid);
            Assert.Equal(2, garen.Stats.Games);
        }

        /// <summary>
        /// The only champion of the team never starts resting: nothing else could be played, and the rest would
        /// never end. Once a teammate is there, the next game with it starts the rest.
        /// </summary>
        [Fact]
        public void ALoneChampionDoesNotRest()
        {
            var (run, annie, garen) = Run();
            run.Team.Remove(garen.Uid);
            run.Pc.Add(garen.Uid);
            annie.Affinity = run.Rules.ObedienceLimit - 1;

            Play(run, PokelolTestData.Annie, win: true);
            Assert.Equal(run.Rules.ObedienceLimit, annie.Affinity);
            Assert.Equal(0, annie.RestLeft);
            Assert.True(Play(run, PokelolTestData.Annie, win: true).Valid);

            run.Pc.Remove(garen.Uid);
            run.Team.Add(garen.Uid);
            Assert.True(Play(run, PokelolTestData.Annie, win: true).Valid);
            Assert.Equal(2, annie.RestLeft);
        }

        /// <summary>
        /// A resting champion left alone in the team is played and the game counts; its rest waits for a teammate.
        /// </summary>
        [Fact]
        public void ARestingChampionLeftAloneCanBePlayed()
        {
            var (run, annie, garen) = Run();
            annie.Affinity = run.Rules.ObedienceLimit;
            annie.RestLeft = 2;
            garen.Status = "dead";

            var rec = Play(run, PokelolTestData.Annie, win: true);

            Assert.True(rec.Valid);
            Assert.Equal(2, annie.RestLeft);
            Assert.Equal(1, annie.Stats.Games);
        }

        /// <summary>
        /// Sad from four games at 0 affinity, gone for sure at ten.
        /// </summary>
        [Fact]
        public void ANeglectedChampionLeavesAtTen()
        {
            var (run, annie, _) = Run();
            run.Rules.ObedienceLimit = 0;
            annie.Affinity = 0;
            for (var i = 0; i < 4; i++)
            {
                Play(run, Garen, win: true);
            }

            Assert.True(annie.Sad);
            Assert.Equal("TRISTE 4/10", PokelolRuleBook.LeaveRisks(run, annie).Single().Short);

            for (var i = 0; i < 5; i++)
            {
                Play(run, Garen, win: true);
            }

            Assert.Equal("alive", annie.Status);
            Play(run, Garen, win: true);
            Assert.Equal("gone", annie.Status);
        }

        /// <summary>
        /// The run is lost once the team has fallen, whatever waits on the PC; an older run goes on while anyone is
        /// left.
        /// </summary>
        /// <param name="version">Engine version of the run.</param>
        /// <param name="over">Whether the run ends.</param>
        [Theory]
        [InlineData(PokelolEngine.RulesV2, true)]
        [InlineData(0, false)]
        public void TheTeamFallingEndsTheRun(int version, bool over)
        {
            var (run, _, garen) = Run(version);
            run.Team.Remove(garen.Uid);
            run.Pc.Add(garen.Uid);

            Play(run, PokelolTestData.Annie, win: false);

            Assert.Equal(over ? "over" : "active", run.Status);
        }

        /// <summary>
        /// The last champion of the team cannot be sent to the PC.
        /// </summary>
        [Fact]
        public void TheTeamKeepsOneChampion()
        {
            var (run, annie, garen) = Run();
            run.TeamChanges = 2;
            PokelolEngine.MoveChampion(run, garen.Uid, "pc", DateTime.UtcNow);

            Assert.Throws<PokelolEngineException>(() => PokelolEngine.MoveChampion(run, annie.Uid, "pc", DateTime.UtcNow));
        }

        /// <summary>
        /// Reaching Challenger wins the run.
        /// </summary>
        [Fact]
        public void ChallengerWinsTheRun()
        {
            var (run, _, _) = Run();
            run.Rank = new PokelolRank { Tier = "GRANDMASTER", Division = "I", Lp = 480 };

            Play(run, PokelolTestData.Annie, win: true, rankAfter: new PokelolRank { Tier = "CHALLENGER", Division = "I", Lp = 520 });

            Assert.Equal("over", run.Status);
            Assert.True(run.Won);
        }

        /// <summary>
        /// A run started at Challenger keeps the tier and counts simulated points: it never ends there.
        /// </summary>
        [Fact]
        public void ARunStartedAtChallengerSimulatesItsPoints()
        {
            var (run, _, _) = Run();
            PokelolEngine.SetRank(run, new PokelolRank { Tier = "CHALLENGER", Division = "I", Lp = 900 }, DateTime.UtcNow);
            Assert.True(run.SimulatedLp);

            var rec = Play(run, PokelolTestData.Annie, win: true, rankAfter: new PokelolRank { Tier = "GRANDMASTER", Division = "I", Lp = 700 });

            Assert.Equal("active", run.Status);
            Assert.Equal("CHALLENGER", run.Rank!.Tier);
            Assert.True(rec.LpDelta > 0);
            Assert.Equal(900 + rec.LpDelta, run.Rank.Lp);
        }

        /// <summary>
        /// The whole page is imposed: the same keystone with other secondary runes breaks the build, the very page
        /// respects it, and an older run still checks the keystone alone.
        /// </summary>
        [Fact]
        public void TheWholeRunePageIsImposed()
        {
            var (run, _, _) = Run();
            var other = Page(perks: new List<int> { 8112, 8126, 8140, 8105, 8226, 8210 }, sub: 8200);

            Assert.True(Play(run, PokelolTestData.Annie, win: true, page: AnniePage).BuildCheck!.Ok);
            var bad = Play(run, PokelolTestData.Annie, win: true, page: other).BuildCheck!;
            Assert.False(bad.Ok);
            Assert.True(bad.BadRunes);

            var (old, _, _) = Run(0);
            Assert.True(Play(old, PokelolTestData.Annie, win: true, page: other).BuildCheck!.Ok);
        }

        /// <summary>
        /// The summoner spells are imposed; an extra one from level 3 allows another.
        /// </summary>
        [Fact]
        public void SummonerSpellsAreImposed()
        {
            var (run, annie, _) = Run();
            annie.Kit.Spells = new List<int> { 4, 14 };

            var bad = Play(run, PokelolTestData.Annie, win: true, spells: new List<int> { 4, 12 }).BuildCheck!;
            Assert.Equal(new List<int> { 12 }, bad.BadSpells);

            annie.Level = 3;
            PokelolEngine.SetExtraSpell(run, annie.Uid, 0, 12, DateTime.UtcNow);
            Assert.True(Play(run, PokelolTestData.Annie, win: true, spells: new List<int> { 4, 12 }).BuildCheck!.Ok);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.SetExtraSpell(run, annie.Uid, 1, 7, DateTime.UtcNow));
        }

        /// <summary>
        /// Spells not known yet are fixed by the next game.
        /// </summary>
        [Fact]
        public void UnknownSpellsAreRecorded()
        {
            var (run, annie, _) = Run();

            Assert.True(Play(run, PokelolTestData.Annie, win: true, spells: new List<int> { 4, 12 }).BuildCheck!.Ok);
            Assert.Equal(new List<int> { 4, 12 }, annie.Kit.Spells);
        }

        /// <summary>
        /// An item outside the build must be changed within two minutes of game time; kept longer, the game earns
        /// nothing.
        /// </summary>
        [Fact]
        public void AnItemKeptTooLongEarnsNothing()
        {
            var (run, annie, _) = Run();
            var held = new List<int> { 3118, 4646, 3068 };

            var first = PokelolEngine.CheckLiveItems(run, annie, "EUW1_1", 600, held, PokelolTestData.Catalog)!;
            Assert.Equal(new List<int> { 3068 }, first.Items);
            Assert.Equal(PokelolEngine.LiveItemDelay, first.SecondsLeft);
            Assert.False(first.Late);

            var late = PokelolEngine.CheckLiveItems(run, annie, "EUW1_1", 600 + PokelolEngine.LiveItemDelay, held, PokelolTestData.Catalog)!;
            Assert.True(late.Late);

            var level = annie.Level;
            var rec = Play(run, PokelolTestData.Annie, win: true);
            Assert.Equal(new List<int> { 3068 }, rec.BuildCheck!.LateItems);
            Assert.Equal(level, annie.Level);
            Assert.Null(run.LiveCheck);
        }

        /// <summary>
        /// An item changed in time clears the warning.
        /// </summary>
        [Fact]
        public void AnItemChangedInTimeIsForgiven()
        {
            var (run, annie, _) = Run();
            PokelolEngine.CheckLiveItems(run, annie, "EUW1_1", 600, new List<int> { 3118, 3068 }, PokelolTestData.Catalog);

            Assert.Null(PokelolEngine.CheckLiveItems(run, annie, "EUW1_1", 690, new List<int> { 3118, 4646 }, PokelolTestData.Catalog));
            Assert.True(Play(run, PokelolTestData.Annie, win: true).BuildCheck!.Ok);
        }

        /// <summary>
        /// A run set aside takes no game; taken back, it ignores the games played meanwhile.
        /// </summary>
        [Fact]
        public void ARunSetAsideTakesNoGame()
        {
            var (run, _, _) = Run();
            run.StartedOn = DateTime.UtcNow.AddHours(-1);
            PokelolEngine.ParkRun(run, DateTime.UtcNow);
            Assert.Equal("parked", run.Status);
            Assert.Equal("run inactive", PokelolEngine.ApplyGame(run, Game(run, PokelolTestData.Annie, true), Context()).Skipped);

            var meanwhile = Game(run, PokelolTestData.Annie, true);
            meanwhile.EndedOn = DateTime.UtcNow.AddMinutes(-5);
            PokelolEngine.ActivateRun(run, DateTime.UtcNow.AddMinutes(-1));
            Assert.Equal("active", run.Status);
            Assert.Equal("run mise de côté", PokelolEngine.ApplyGame(run, meanwhile, Context()).Skipped);
        }

        /// <summary>
        /// A run read from before: its whims calm down one point under the limit, and the PC lets everyone stay.
        /// </summary>
        [Fact]
        public void AnOlderRunIsUpgradedOnRead()
        {
            var (run, annie, _) = Run(0);
            run.Upgrades.Clear();
            run.Rules.PcLeaveAfter = 20;
            annie.Affinity = run.Rules.ObedienceLimit;
            annie.Whim = "Tank";

            PokelolEngine.UpgradeRun(run);

            Assert.Null(annie.Whim);
            Assert.Equal(run.Rules.ObedienceLimit - 1, annie.Affinity);
            Assert.Equal(0, run.Rules.PcLeaveAfter);

            run.Rules.PcLeaveAfter = 15;
            PokelolEngine.UpgradeRun(run);
            Assert.Equal(15, run.Rules.PcLeaveAfter);
        }

        private static PokelolRunePage Page(List<int> perks, int sub) => new PokelolRunePage
        {
            Keystone = perks[0],
            Primary = AnniePage.Primary,
            Sub = sub,
            Perks = perks,
            Shards = AnniePage.Shards.ToList(),
        };

        private static (PokelolRunState Run, PokelolChampion Annie, PokelolChampion Garen) Run(int version = PokelolEngine.CurrentVersion)
        {
            var rules = new PokelolRules();
            PokelolChampion Champion(string uid, string key, string name) => new PokelolChampion
            {
                Uid = uid,
                ChampionId = name,
                Key = key,
                Name = name,
                Level = 1,
                Build = "AP",
                Affinity = rules.AffinityStart,
                Kit = new PokelolKit { Items = AnnieItems.ToList(), Keystone = AnniePage.Keystone, Page = AnniePage, From = "opgg", Recorded = true },
            };

            var annie = Champion("c1", PokelolTestData.Annie, "Annie");
            var garen = Champion("c2", Garen, "Garen");
            var run = new PokelolRunState
            {
                Id = 1,
                PlayerId = 7,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Rules = rules,
                Version = version,
                Upgrades = new List<string> { "pc-free" },
                Champions = new List<PokelolChampion> { annie, garen },
                Team = new List<string> { annie.Uid, garen.Uid },
            };
            return (run, annie, garen);
        }

        private static PokelolContext Context() => new PokelolContext { Catalog = PokelolTestData.Catalog, Now = DateTime.UtcNow };

        private static PokelolNormalizedGame Game(PokelolRunState run, string key, bool win, PokelolRunePage? page = null, List<int>? spells = null, PokelolRank? rankAfter = null) => new PokelolNormalizedGame
        {
            GameId = $"EUW1_{run.Games.Count + 1}",
            MatchId = $"EUW1_{run.Games.Count + 1}",
            QueueId = 420,
            EndedOn = DateTime.UtcNow,
            Duration = 1800,
            RankAfter = rankAfter,
            Me = new PokelolNormalizedPlayer
            {
                ChampionKey = key,
                Win = win,
                Items = AnnieItems.ToList(),
                Perks = page ?? AnniePage,
                Spells = spells ?? new List<int>(),
            },
        };

        private static PokelolGameRecord Play(PokelolRunState run, string key, bool win, PokelolRunePage? page = null, List<int>? spells = null, PokelolRank? rankAfter = null)
        {
            PokelolEngine.ApplyGame(run, Game(run, key, win, page, spells, rankAfter), Context());
            return run.Games.Last();
        }
    }
}
