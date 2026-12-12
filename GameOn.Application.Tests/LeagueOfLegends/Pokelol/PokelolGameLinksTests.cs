// <copyright file="PokelolGameLinksTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// Which runs recorded which crew games: the history's badges and the match page's band.
    /// </summary>
    public class PokelolGameLinksTests
    {
        /// <summary>
        /// Match IDs come repeated or comma-separated; blanks, duplicates and absurd lengths are dropped, and at most 50 are read.
        /// </summary>
        [Fact]
        public void MatchIdsAreCleaned()
        {
            var ids = PokelolGameLinks.Clean(new[] { "EUW1_1, EUW1_2", "EUW1_1", " ", new string('x', 41), "EUW1_3" });
            Assert.Equal(new List<string> { "EUW1_1", "EUW1_2", "EUW1_3" }, ids);
            Assert.Empty(PokelolGameLinks.Clean(null));
            Assert.Equal(PokelolGameLinks.MaxMatchIds, PokelolGameLinks.Clean(Enumerable.Range(0, 80).Select(i => $"EUW1_{i}")).Count);
        }

        /// <summary>
        /// Each run that recorded an asked game gives one link, with its team, the champion's nickname and the record;
        /// games nobody asked about and runs holding none are left out; links follow the order asked.
        /// </summary>
        [Fact]
        public void LinksFollowTheGamesAsked()
        {
            var mel = new PokelolChampion { Uid = "c1", Name = "Mel", Nickname = "issandre" };
            var mine = Run(44, 50, 5, new[] { mel }, Game(1, "EUW1_B", "c1", valid: true), Game(2, "EUW1_X", "c1", valid: false));
            var mate = Run(43, 7, 12, Array.Empty<PokelolChampion>(), Game(1, "EUW1_B", null, valid: true), Game(2, "EUW1_A", null, valid: true));
            var idle = Run(40, 50, 3, Array.Empty<PokelolChampion>(), Game(1, "EUW1_Z", null, valid: true));
            var teams = new Dictionary<(string MatchId, int PlayerId), int> { [("EUW1_B", 50)] = 100, [("EUW1_B", 7)] = 100 };

            var links = PokelolGameLinks.Build(new[] { "EUW1_A", "EUW1_B" }, new[] { mine, mate, idle }, teams);

            Assert.Equal(new[] { ("EUW1_A", 43), ("EUW1_B", 43), ("EUW1_B", 44) }, links.Select(x => (x.MatchId, x.RunId)));
            var leadoff = links.Single(x => x.RunId == 44);
            Assert.Equal((50, 100, 5, "issandre", 1), (leadoff.PlayerId, leadoff.TeamId!.Value, leadoff.Number, leadoff.Nickname, leadoff.Game.No));
            Assert.Null(links.Single(x => x.MatchId == "EUW1_A").TeamId);
            Assert.Equal(string.Empty, links.Single(x => x.MatchId == "EUW1_A").Nickname);
        }

        private static (PokelolRun Entity, PokelolRunState State) Run(int id, int playerId, int number, PokelolChampion[] champions, params PokelolGameRecord[] games)
        {
            var player = new Player { Id = playerId, Nickname = $"p{playerId}" };
            var entity = new PokelolRun { Id = id, PlayerId = playerId, Number = number, Player = player };
            var state = new PokelolRunState { Id = id, PlayerId = playerId, Number = number, Mode = "normal", Status = "active", Champions = champions.ToList(), Games = games.ToList() };
            return (entity, state);
        }

        private static PokelolGameRecord Game(int no, string matchId, string? uid, bool valid)
            => new PokelolGameRecord { No = no, MatchId = matchId, Uid = uid, Valid = valid, ChampionName = "Mel" };
    }
}
