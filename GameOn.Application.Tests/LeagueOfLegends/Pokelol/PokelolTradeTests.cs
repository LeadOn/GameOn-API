// <copyright file="PokelolTradeTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using Xunit;

    /// <summary>
    /// Trades between two players' runs of one queue: a champion for a champion, gold on top, everything kept but the
    /// affinity, one trade every five valid games per run.
    /// </summary>
    public class PokelolTradeTests
    {
        /// <summary>
        /// Each run gets the other's champion in the place of its own, as it was but at a new champion's affinity, and
        /// the gold moves; both then wait five games.
        /// </summary>
        [Fact]
        public void ATradeSwapsTheChampionsAndTheGold()
        {
            var (mine, theirs) = Runs();
            var annie = PokelolEngine.GetChamp(mine, "c1")!;
            annie.Level = 6;
            annie.Affinity = 3;
            annie.RestLeft = 2;
            annie.Nickname = "Flamme";
            annie.SkinNum = 5;

            var (_, accepted) = PokelolEngine.ApplyTrade(mine, "Julien", "c1", 100, null, theirs, "Léa", "c2", 0, new Dictionary<string, List<int>> { ["1"] = new List<int> { 5 } }, DateTime.UtcNow);

            Assert.Single(mine.Team);
            var garen = PokelolEngine.GetChamp(mine, mine.Team[0])!;
            Assert.Equal(("86", "trade", 0), (garen.Key, garen.ObtainedHow, garen.Affinity));

            // The champion given stays in its run, out of the team, so the run's history keeps it.
            var given = PokelolEngine.GetChamp(mine, "c1")!;
            Assert.Equal(("traded", "Léa"), (given.Status, given.TradedWith));
            Assert.DoesNotContain("c1", mine.Team.Concat(mine.Pc));
            Assert.Equal(2, mine.Champions.Count);

            var received = PokelolEngine.GetChamp(theirs, theirs.Team[0])!;
            Assert.Equal(("1", 6, "Flamme", 5), (received.Key, received.Level, received.Nickname, received.SkinNum));
            Assert.Equal((0, 0), (received.Affinity, received.RestLeft));
            Assert.Equal((400, 600), (mine.Gold, theirs.Gold));
            Assert.Single(accepted.Toasts);
            Assert.Contains(theirs.Journal, e => e.Type == "trade");

            Assert.Equal(5, PokelolEngine.TradeWait(mine));
            mine.ValidGames += 5;
            Assert.Equal(0, PokelolEngine.TradeWait(mine));
        }

        /// <summary>
        /// The half level a defeat gave follows the champion, but not into a run of older rules, where nothing would complete it.
        /// </summary>
        /// <param name="version">Rules version of the run that receives it.</param>
        /// <param name="kept">Whether it keeps its half level.</param>
        [Theory]
        [InlineData(PokelolEngine.RulesV6, true)]
        [InlineData(PokelolEngine.RulesV5, false)]
        public void AHalfLevelFollowsTheChampionUnderTheSameRules(int version, bool kept)
        {
            var (mine, theirs) = Runs();
            (mine.Version, theirs.Version) = (PokelolEngine.RulesV6, version);
            PokelolEngine.GetChamp(mine, "c1")!.HalfLevel = true;

            PokelolEngine.ApplyTrade(mine, "Julien", "c1", 0, null, theirs, "Léa", "c2", 0, null, DateTime.UtcNow);

            Assert.Equal(kept, PokelolEngine.GetChamp(theirs, theirs.Team[0])!.HalfLevel);
        }

        /// <summary>
        /// A skin the receiving player does not own comes back to the base skin.
        /// </summary>
        [Fact]
        public void ASkinNotOwnedIsNotKept()
        {
            var (mine, theirs) = Runs();
            PokelolEngine.GetChamp(mine, "c1")!.SkinNum = 5;

            PokelolEngine.ApplyTrade(mine, "Julien", "c1", 0, null, theirs, "Léa", "c2", 0, null, DateTime.UtcNow);

            Assert.Equal(0, PokelolEngine.GetChamp(theirs, theirs.Team[0])!.SkinNum);
        }

        /// <summary>
        /// A champion evolved in a run older than version 5 loses its second life in a version 5 run, which has none: its
        /// evolution counts as the first of the two. An older run keeps it.
        /// </summary>
        /// <param name="version">Engine version of the receiving run.</param>
        /// <param name="secondLife">Whether the second life is kept.</param>
        /// <param name="stage">Evolutions counted.</param>
        [Theory]
        [InlineData(PokelolEngine.RulesV5, false, 1)]
        [InlineData(PokelolEngine.RulesV4, true, 0)]
        public void AnOldEvolutionBringsNoSecondLifeToVersion5(int version, bool secondLife, int stage)
        {
            var (mine, theirs) = Runs();
            mine.Version = PokelolEngine.RulesV4;
            theirs.Version = version;
            var annie = PokelolEngine.GetChamp(mine, "c1")!;
            annie.Level = 10;
            annie.SkinNum = 5;
            annie.SkinName = "Skin 5";
            annie.PreEvolution = new PokelolEvolution { Build = "AP", Kit = new PokelolKit() };

            PokelolEngine.ApplyTrade(mine, "Julien", "c1", 0, null, theirs, "Léa", "c2", 0, new Dictionary<string, List<int>> { ["1"] = new List<int> { 5 } }, DateTime.UtcNow);

            var received = PokelolEngine.GetChamp(theirs, theirs.Team[0])!;
            Assert.Equal((secondLife, stage, 5), (received.PreEvolution is not null, received.EvolutionStage, received.SkinNum));
            Assert.Equal(secondLife ? Array.Empty<int>() : new[] { 5 }, received.EvolvedSkins.Select(s => s.Num));
        }

        /// <summary>
        /// A champion once in the run never comes back by a trade, as for the wheels: neither one that fell nor one
        /// traded away before.
        /// </summary>
        [Fact]
        public void AChampionOnceInTheRunDoesNotComeBack()
        {
            var (mine, theirs) = Runs();
            string? Problem() => PokelolEngine.TradeProblem(mine, "Julien", "c1", 0, theirs, "Léa", "c2", 0);

            var fallen = Champion("c9", "86", "Garen");
            fallen.Status = "dead";
            mine.Champions.Add(fallen);
            Assert.Equal("Julien a déjà eu Garen dans sa run : il ne revient pas.", Problem());

            fallen.Status = "traded";
            Assert.Equal("Julien a déjà eu Garen dans sa run : il ne revient pas.", Problem());

            // Traded back once the wait is over: Annie went to Léa, she cannot come back to Julien.
            mine.Champions.Remove(fallen);
            PokelolEngine.ApplyTrade(mine, "Julien", "c1", 0, null, theirs, "Léa", "c2", 0, null, DateTime.UtcNow);
            mine.ValidGames += 5;
            theirs.ValidGames += 5;
            var annieAtLea = theirs.Team[0];
            var garenAtJulien = mine.Team[0];
            Assert.Equal(
                "Julien a déjà eu Annie dans sa run : il ne revient pas.",
                PokelolEngine.TradeProblem(mine, "Julien", garenAtJulien, 0, theirs, "Léa", annieAtLea, 0));
        }

        /// <summary>
        /// What stops a trade: another queue, gold not there, a champion already held, an egg parent, the wait.
        /// </summary>
        [Fact]
        public void ATradeIsRefusedWhenARuleSaysNo()
        {
            var (mine, theirs) = Runs();
            string? Problem(int gold = 0) => PokelolEngine.TradeProblem(mine, "Julien", "c1", gold, theirs, "Léa", "c2", 0);

            Assert.Null(Problem());
            Assert.Equal("Julien n’a que 500 or, pas 900.", Problem(900));

            theirs.Mode = "flex";
            Assert.Equal("On n’échange qu’entre runs de la même file.", Problem());
            theirs.Mode = "solo";

            mine.Champions.Add(Champion("c9", "86", "Garen"));
            mine.Pc.Add("c9");
            Assert.Equal("Julien a déjà Garen.", Problem());
            mine.Pc.Clear();
            mine.Champions.RemoveAll(c => c.Uid == "c9");

            theirs.Eggs.Add(new PokelolEgg { Status = "incubating", Parents = new List<PokelolEggParent> { new PokelolEggParent { Uid = "c2" } } });
            Assert.Contains("parent d’un œuf", Problem());
            theirs.Eggs.Clear();

            theirs.LastTradeGame = theirs.ValidGames - 3;
            Assert.Equal("Léa pourra échanger dans 2 games.", Problem());
        }

        private static (PokelolRunState Mine, PokelolRunState Theirs) Runs()
        {
            PokelolRunState Run(int id, int player, PokelolChampion c) => new PokelolRunState
            {
                Id = id,
                PlayerId = player,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Rules = PokelolRuleBook.DefaultRules(),
                Version = PokelolEngine.CurrentVersion,
                Seq = 2,
                ValidGames = 10,
                Gold = 500,
                Champions = new List<PokelolChampion> { c },
                Team = new List<string> { c.Uid },
            };

            return (Run(1, 7, Champion("c1", PokelolTestData.Annie, "Annie")), Run(2, 8, Champion("c2", "86", "Garen")));
        }

        private static PokelolChampion Champion(string uid, string key, string name) => new PokelolChampion
        {
            Uid = uid,
            ChampionId = name,
            Key = key,
            Name = name,
            Level = 2,
            Affinity = 2,
            Kit = new PokelolKit { Items = new List<int> { 3118, 4646 }, From = "opgg", Recorded = true },
        };
    }
}
