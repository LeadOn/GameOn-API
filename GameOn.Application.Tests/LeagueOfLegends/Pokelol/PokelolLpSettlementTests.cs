// <copyright file="PokelolLpSettlementTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// LP that come after their game: when Riot is still asked, which rank reading is the game's, and a Challenger reached
    /// by a game settled once the run is no longer played.
    /// </summary>
    public class PokelolLpSettlementTests
    {
        private static readonly DateTime End = new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// A run no longer played still asks Riot while one of its games awaits its LP, and no longer once settled.
        /// </summary>
        /// <param name="status">Status of the run.</param>
        /// <param name="pending">Whether its last game awaits its LP.</param>
        /// <param name="expected">Whether Riot is asked.</param>
        [Theory]
        [InlineData("active", false, true)]
        [InlineData("paused", false, true)]
        [InlineData("over", true, true)]
        [InlineData("over", false, false)]
        [InlineData("parked", true, true)]
        [InlineData("parked", false, false)]
        [InlineData("abandoned", true, true)]
        public void AnEndedRunAsksRiotForItsLastGame(string status, bool pending, bool expected)
        {
            var run = new PokelolRunState { Status = status, Games = new List<PokelolGameRecord> { new PokelolGameRecord { No = 1, LpPending = pending } } };

            Assert.Equal(expected, PokelolLpSettlement.NeedsRiot(run));
        }

        /// <summary>
        /// The rank read after a game is its own until the account's next ranked game ends: a later reading, which holds
        /// the LP of several games, is never taken.
        /// </summary>
        [Fact]
        public void AGameNeverTakesTheRankOfALaterOne()
        {
            var before = Snapshot(-60, 10);
            var own = Snapshot(5, 30);
            var corrected = Snapshot(12, 32);
            var later = Snapshot(90, 75);
            var otherGame = End.AddMinutes(45);

            Assert.Equal(75, PokelolLpSettlement.RankAfter(End, new[] { before, later }, new[] { End })!.Lp);
            Assert.Equal(32, PokelolLpSettlement.RankAfter(End, new[] { later, corrected, own, before }, new[] { End, otherGame })!.Lp);
            Assert.Null(PokelolLpSettlement.RankAfter(End, new[] { before, later }, new[] { End, otherGame }));
            Assert.Null(PokelolLpSettlement.RankAfter(End, new[] { before }, new[] { End }));
        }

        /// <summary>
        /// The game that reached Challenger wins the run although a later defeat ended it before the LP came: the end stays
        /// when it was, and the games counted are those up to the win.
        /// </summary>
        [Fact]
        public void AChallengerSettledLateWinsARunLostSince()
        {
            var run = Climbing();
            var ended = End.AddMinutes(40);
            run.Games.Add(new PokelolGameRecord { No = 2, Uid = "c1", Valid = true, LpPending = true, EndedOn = ended });
            run.ValidGames = 2;
            run.Status = "over";
            run.EndedOn = ended;

            PokelolEngine.SettleLp(run, run.Games[0], 20, Rank("CHALLENGER", 510), End.AddHours(1));

            Assert.True(run.Won);
            Assert.Equal(("over", ended), (run.Status, run.EndedOn!.Value));
            Assert.Contains("en 1 games", Assert.Single(run.Journal, e => e.Type == "run_won").Text);

            // The defeat behind it takes the tier back, not the win, nor is it won twice.
            PokelolEngine.SettleLp(run, run.Games[1], -20, Rank("GRANDMASTER", 490), End.AddHours(1));
            Assert.True(run.Won);
            Assert.Single(run.Journal, e => e.Type == "run_won");
        }

        /// <summary>
        /// Set aside before the LP came, the run is won all the same; archived, it stays archived.
        /// </summary>
        /// <param name="status">Status of the run when the LP come.</param>
        /// <param name="won">Whether it is won.</param>
        [Theory]
        [InlineData("active", true)]
        [InlineData("parked", true)]
        [InlineData("abandoned", false)]
        public void AChallengerSettledLateWinsARunSetAside(string status, bool won)
        {
            var run = Climbing();
            run.Status = status;

            PokelolEngine.SettleLp(run, run.Games[0], 20, Rank("CHALLENGER", 510), End.AddHours(1));

            Assert.Equal((won, won ? "over" : status), (run.Won, run.Status));
            Assert.Equal(won ? End.AddHours(1) : null, run.EndedOn);
        }

        // One game counted at Grandmaster, its LP still to come.
        private static PokelolRunState Climbing()
        {
            var rules = PokelolRuleBook.DefaultRules();
            rules.PlacementGames = 0;
            return new PokelolRunState
            {
                Id = 1,
                PlayerId = 7,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Rules = rules,
                Version = PokelolEngine.CurrentVersion,
                ValidGames = 1,
                Rank = Rank("GRANDMASTER", 490),
                Champions = new List<PokelolChampion> { new PokelolChampion { Uid = "c1", Key = "86", ChampionId = "Garen", Name = "Garen", Level = 1 } },
                Team = new List<string> { "c1" },
                Games = new List<PokelolGameRecord> { new PokelolGameRecord { No = 1, Uid = "c1", Valid = true, Win = true, LpPending = true, EndedOn = End } },
            };
        }

        private static PokelolRank Rank(string tier, int lp) => new PokelolRank { Tier = tier, Division = "I", Lp = lp };

        private static LeagueOfLegendsRankHistory Snapshot(int minutes, int lp)
            => new LeagueOfLegendsRankHistory { CreatedOn = End.AddMinutes(minutes), Tier = "GOLD", Rank = "IV", LeaguePoints = lp };
    }
}
