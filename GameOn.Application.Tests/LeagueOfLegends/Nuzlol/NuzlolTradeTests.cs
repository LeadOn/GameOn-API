// <copyright file="NuzlolTradeTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Nuzlol
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using Xunit;

    /// <summary>
    /// Trades between two players' runs of one queue: a champion for a champion, gold on top, everything kept but the
    /// affinity, one trade every five valid games per run.
    /// </summary>
    public class NuzlolTradeTests
    {
        /// <summary>
        /// Each run gets the other's champion in the place of its own, as it was but at a new champion's affinity, and
        /// the gold moves; both then wait five games.
        /// </summary>
        [Fact]
        public void ATradeSwapsTheChampionsAndTheGold()
        {
            var (mine, theirs) = Runs();
            var annie = NuzlolEngine.GetChamp(mine, "c1")!;
            annie.Level = 6;
            annie.Affinity = 3;
            annie.RestLeft = 2;
            annie.Nickname = "Flamme";
            annie.SkinNum = 5;

            var (_, accepted) = NuzlolEngine.ApplyTrade(mine, "Julien", "c1", 100, null, theirs, "Léa", "c2", 0, new Dictionary<string, List<int>> { ["1"] = new List<int> { 5 } }, DateTime.UtcNow);

            Assert.Single(mine.Team);
            var garen = NuzlolEngine.GetChamp(mine, mine.Team[0])!;
            Assert.Equal(("86", "trade", 0), (garen.Key, garen.ObtainedHow, garen.Affinity));
            Assert.DoesNotContain(mine.Champions, c => c.Uid == "c1");

            var received = NuzlolEngine.GetChamp(theirs, theirs.Team[0])!;
            Assert.Equal(("1", 6, "Flamme", 5), (received.Key, received.Level, received.Nickname, received.SkinNum));
            Assert.Equal((0, 0), (received.Affinity, received.RestLeft));
            Assert.Equal((400, 600), (mine.Gold, theirs.Gold));
            Assert.Single(accepted.Toasts);
            Assert.Contains(theirs.Journal, e => e.Type == "trade");

            Assert.Equal(5, NuzlolEngine.TradeWait(mine));
            mine.ValidGames += 5;
            Assert.Equal(0, NuzlolEngine.TradeWait(mine));
        }

        /// <summary>
        /// A skin the receiving player does not own comes back to the base skin.
        /// </summary>
        [Fact]
        public void ASkinNotOwnedIsNotKept()
        {
            var (mine, theirs) = Runs();
            NuzlolEngine.GetChamp(mine, "c1")!.SkinNum = 5;

            NuzlolEngine.ApplyTrade(mine, "Julien", "c1", 0, null, theirs, "Léa", "c2", 0, null, DateTime.UtcNow);

            Assert.Equal(0, NuzlolEngine.GetChamp(theirs, theirs.Team[0])!.SkinNum);
        }

        /// <summary>
        /// What stops a trade: another queue, gold not there, a champion already held, an egg parent, the wait.
        /// </summary>
        [Fact]
        public void ATradeIsRefusedWhenARuleSaysNo()
        {
            var (mine, theirs) = Runs();
            string? Problem(int gold = 0) => NuzlolEngine.TradeProblem(mine, "Julien", "c1", gold, theirs, "Léa", "c2", 0);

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

            theirs.Eggs.Add(new NuzlolEgg { Status = "incubating", Parents = new List<NuzlolEggParent> { new NuzlolEggParent { Uid = "c2" } } });
            Assert.Contains("parent d’un œuf", Problem());
            theirs.Eggs.Clear();

            theirs.LastTradeGame = theirs.ValidGames - 3;
            Assert.Equal("Léa pourra échanger dans 2 games.", Problem());
        }

        private static (NuzlolRunState Mine, NuzlolRunState Theirs) Runs()
        {
            NuzlolRunState Run(int id, int player, NuzlolChampion c) => new NuzlolRunState
            {
                Id = id,
                PlayerId = player,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Rules = NuzlolRuleBook.DefaultRules(),
                Version = NuzlolEngine.CurrentVersion,
                Seq = 2,
                ValidGames = 10,
                Gold = 500,
                Champions = new List<NuzlolChampion> { c },
                Team = new List<string> { c.Uid },
            };

            return (Run(1, 7, Champion("c1", NuzlolTestData.Annie, "Annie")), Run(2, 8, Champion("c2", "86", "Garen")));
        }

        private static NuzlolChampion Champion(string uid, string key, string name) => new NuzlolChampion
        {
            Uid = uid,
            ChampionId = name,
            Key = key,
            Name = name,
            Level = 2,
            Affinity = 2,
            Kit = new NuzlolKit { Items = new List<int> { 3118, 4646 }, From = "opgg", Recorded = true },
        };
    }
}
