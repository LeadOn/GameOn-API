// <copyright file="ValGameAdvancedStatCalculatorTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Valorant.Matches
{
    using GameOn.Application.Valorant.Matches.Services;
    using GameOn.Domain;
    using Xunit;
    using static GameOn.Application.Tests.Valorant.Matches.ValMatchTestData;

    /// <summary>
    /// The round-level stats of a participation: sides, buy types, trades, clutches and kill distances.
    /// </summary>
    public class ValGameAdvancedStatCalculatorTests
    {
        private const string Competitive = "competitive";

        /// <summary>
        /// A round's attacker is read off its winner and the winner's role, then off the team that planted;
        /// a value left by an earlier pass is cleared first.
        /// </summary>
        [Fact]
        public void SidesFromWinnerRoleThenPlant()
        {
            var rounds = Rounds(4);
            rounds[0].WinningTeam = Blue;
            rounds[0].WinningTeamRole = "Attacker";
            rounds[1].WinningTeam = Blue;
            rounds[1].WinningTeamRole = "defender";
            rounds[2].PlantPlayerPuuid = "B1";
            rounds[3].AttackingTeam = Blue;

            // No known halves: nothing is inferred.
            ValGameAdvancedStatCalculator.ResolveSides(rounds, TwoByTwo(), queueId: null);

            Assert.Equal(new[] { Blue, Red, Red, null }, rounds.Select(r => r.AttackingTeam));
        }

        /// <summary>
        /// In a competitive game, one known round tells every other: sides swap at round 12, then every overtime
        /// round, the first overtime round played like the first half.
        /// </summary>
        [Fact]
        public void SidesInferredFromOneRoundOfTheFirstHalf()
        {
            var rounds = Rounds(26);
            rounds[0].WinningTeam = Blue;
            rounds[0].WinningTeamRole = "Attacker";

            ValGameAdvancedStatCalculator.ResolveSides(rounds, TwoByTwo(), Competitive);

            Assert.All(rounds.Take(12), r => Assert.Equal(Blue, r.AttackingTeam));
            Assert.All(rounds.Skip(12).Take(12), r => Assert.Equal(Red, r.AttackingTeam));
            Assert.Equal(Blue, rounds[24].AttackingTeam);
            Assert.Equal(Red, rounds[25].AttackingTeam);
        }

        /// <summary>
        /// A known round of the second half tells the first half too.
        /// </summary>
        [Fact]
        public void SidesInferredFromTheSecondHalf()
        {
            var rounds = Rounds(25);
            rounds[13].WinningTeam = Red;
            rounds[13].WinningTeamRole = "Attacker";

            ValGameAdvancedStatCalculator.ResolveSides(rounds, TwoByTwo(), "Unrated");

            Assert.Equal(Blue, rounds[0].AttackingTeam);
            Assert.Equal(Blue, rounds[11].AttackingTeam);
            Assert.Equal(Red, rounds[12].AttackingTeam);
            Assert.Equal(Blue, rounds[24].AttackingTeam);
        }

        /// <summary>
        /// Swiftplay halves last four rounds.
        /// </summary>
        [Fact]
        public void SwiftplayHalvesLastFourRounds()
        {
            var rounds = Rounds(9);
            rounds[5].PlantPlayerPuuid = "b1";

            ValGameAdvancedStatCalculator.ResolveSides(rounds, TwoByTwo(), "swiftplay");

            Assert.All(rounds.Take(4), r => Assert.Equal(Blue, r.AttackingTeam));
            Assert.All(rounds.Skip(4).Take(4), r => Assert.Equal(Red, r.AttackingTeam));
            Assert.Equal(Blue, rounds[8].AttackingTeam);
        }

        /// <summary>
        /// Sides are only told between exactly two teams.
        /// </summary>
        [Fact]
        public void SidesNeedTwoTeams()
        {
            var rounds = Rounds(2);
            rounds[0].WinningTeam = Blue;
            rounds[0].WinningTeamRole = "Attacker";
            var oneTeam = new[] { Participant(1, "a1", Blue), Participant(2, "a2", Blue), Participant(3, "x", null) };

            ValGameAdvancedStatCalculator.ResolveSides(rounds, oneTeam, Competitive);

            Assert.All(rounds, r => Assert.Null(r.AttackingTeam));
        }

        /// <summary>
        /// With every round's side known, rounds, wins, kills, deaths and round scores split into attack and
        /// defense.
        /// </summary>
        [Fact]
        public void SidesSplitThePlayerStats()
        {
            var participants = WithStats(TwoByTwo());
            var a1 = participants[0];
            var rounds = Rounds(4);
            SetRound(rounds[0], attacker: Blue, winner: Blue);
            SetRound(rounds[1], attacker: Blue, winner: Red);
            SetRound(rounds[2], attacker: Red, winner: Blue);
            SetRound(rounds[3], attacker: Red, winner: Blue);
            var kills = new[]
            {
                Kill(0, 1000, "a1", "b1"),
                Kill(1, 1000, "b1", "a1"),
                Kill(2, 1000, "a1", "b2"),
                Kill(2, 2000, "a1", "b1"),
                Kill(3, 1000, "b2", "a1"),
            };
            var roundStats = new[] { RoundStat(0, "A1", score: 200), RoundStat(1, "a1", score: 50), RoundStat(2, "a1", score: 400) };

            ValGameAdvancedStatCalculator.ComputeAll(participants, rounds, kills, roundStats, Competitive);

            var stat = a1.Stats!;
            Assert.Equal(2, stat.AttackRounds);
            Assert.Equal(1, stat.AttackRoundsWon);
            Assert.Equal(1, stat.AttackKills);
            Assert.Equal(1, stat.AttackDeaths);
            Assert.Equal(250, stat.AttackScore);
            Assert.Equal(2, stat.DefenseRounds);
            Assert.Equal(2, stat.DefenseRoundsWon);
            Assert.Equal(2, stat.DefenseKills);
            Assert.Equal(1, stat.DefenseDeaths);
            Assert.Equal(400, stat.DefenseScore);
        }

        /// <summary>
        /// A single round with an unknown side leaves the whole split unknown.
        /// </summary>
        [Fact]
        public void SidesUnknownWhenOneRoundIsUnknown()
        {
            var participants = WithStats(TwoByTwo());
            var rounds = Rounds(2);
            SetRound(rounds[0], attacker: Blue, winner: Blue);
            rounds[1].WinningTeam = Red;

            ValGameAdvancedStatCalculator.ComputeAll(participants, rounds, Array.Empty<ValGameKill>(), Array.Empty<ValGameRoundPlayerStat>(), Competitive);

            var stat = participants[0].Stats!;
            Assert.Null(stat.AttackRounds);
            Assert.Null(stat.AttackRoundsWon);
            Assert.Null(stat.DefenseRounds);
            Assert.Null(stat.DefenseScore);
        }

        /// <summary>
        /// The first round of each half is a pistol round; the others are sorted by loadout value (eco under
        /// 2,000, full buy from 3,900, force buy in between), rounds without the player's loadout skipped.
        /// </summary>
        [Fact]
        public void BuyTypesByLoadout()
        {
            var participants = WithStats(TwoByTwo());
            var rounds = new List<ValGameRound>
            {
                Round(0, Blue),
                Round(1, Blue),
                Round(2, Red),
                Round(3, Blue),
                Round(4, Blue),
                Round(12, Red),
                Round(13, Blue),
            };
            var roundStats = new[]
            {
                RoundStat(0, "a1", loadout: 800),
                RoundStat(1, "a1", loadout: ValGameAdvancedStatCalculator.EcoLoadoutCeiling - 1),
                RoundStat(2, "a1", loadout: ValGameAdvancedStatCalculator.EcoLoadoutCeiling),
                RoundStat(3, "a1", loadout: ValGameAdvancedStatCalculator.FullBuyLoadoutFloor - 1),
                RoundStat(12, "a1", loadout: 800),
                RoundStat(13, "A1", loadout: ValGameAdvancedStatCalculator.FullBuyLoadoutFloor),
            };

            ValGameAdvancedStatCalculator.ComputeAll(participants, rounds, Array.Empty<ValGameKill>(), roundStats, Competitive);

            var stat = participants[0].Stats!;
            Assert.Equal(2, stat.PistolRounds);
            Assert.Equal(1, stat.PistolRoundsWon);
            Assert.Equal(1, stat.EcoRounds);
            Assert.Equal(1, stat.EcoRoundsWon);
            Assert.Equal(2, stat.ForceBuyRounds);
            Assert.Equal(1, stat.ForceBuyRoundsWon);
            Assert.Equal(1, stat.FullBuyRounds);
            Assert.Equal(1, stat.FullBuyRoundsWon);
        }

        /// <summary>
        /// Buy types only exist for the standard modes.
        /// </summary>
        /// <param name="queueId">Normalized queue ID.</param>
        [Theory]
        [InlineData("swiftplay")]
        [InlineData("deathmatch")]
        [InlineData(null)]
        public void BuyTypesOnlyInStandardModes(string? queueId)
        {
            var participants = WithStats(TwoByTwo());
            var roundStats = new[] { RoundStat(1, "a1", loadout: 4500) };

            ValGameAdvancedStatCalculator.ComputeAll(participants, Rounds(3), Array.Empty<ValGameKill>(), roundStats, queueId);

            var stat = participants[0].Stats!;
            Assert.Null(stat.PistolRounds);
            Assert.Null(stat.EcoRounds);
            Assert.Null(stat.ForceBuyRounds);
            Assert.Null(stat.FullBuyRounds);
        }

        /// <summary>
        /// A trade is the kill of an enemy who killed a teammate up to five seconds before.
        /// </summary>
        [Fact]
        public void TradesWithinFiveSeconds()
        {
            var participants = WithStats(TwoByTwo());
            var kills = new[]
            {
                // Round 0: traded at the edge of the window.
                Kill(0, 1000, "b1", "a1"),
                Kill(0, 6000, "a2", "b1"),

                // Round 1: avenged too late.
                Kill(1, 1000, "b1", "a2"),
                Kill(1, 6001, "a1", "b1"),
            };

            ValGameAdvancedStatCalculator.ComputeAll(participants, Rounds(2), kills, Array.Empty<ValGameRoundPlayerStat>(), Competitive);

            var a1 = participants[0].Stats!;
            var a2 = participants[1].Stats!;
            Assert.Equal(0, a1.TradeKills);
            Assert.Equal(1, a1.TradedDeaths);
            Assert.Equal(1, a2.TradeKills);
            Assert.Equal(0, a2.TradedDeaths);
        }

        /// <summary>
        /// The last player of a team facing enemies is in a clutch, counted against the enemies alive; both teams
        /// can clutch in one round.
        /// </summary>
        [Fact]
        public void ClutchesForBothLastPlayers()
        {
            var participants = WithStats(TwoByTwo());
            var roundStats = new[] { RoundStat(0, "a1"), RoundStat(0, "a2"), RoundStat(0, "b1"), RoundStat(0, "b2") };
            var kills = new[]
            {
                Kill(0, 1000, "b1", "a2"),
                Kill(0, 2000, "a1", "b1"),
                Kill(0, 3000, "a1", "b2"),
            };

            ValGameAdvancedStatCalculator.ComputeAll(participants, new[] { Round(0, Blue) }, kills, roundStats, Competitive);

            var a1 = participants[0].Stats!;
            Assert.Equal(1, a1.ClutchAttempts);
            Assert.Equal(1, a1.Clutch1v2Won);
            Assert.Equal(0, a1.Clutch1v1Won);

            var b2 = participants[3].Stats!;
            Assert.Equal(1, b2.ClutchAttempts);
            Assert.Equal(0, b2.Clutch1v1Won);

            Assert.Equal(0, participants[1].Stats!.ClutchAttempts);
            Assert.Equal(0, participants[2].Stats!.ClutchAttempts);
        }

        /// <summary>
        /// A player missing from the round stats (disconnected) is not counted alive.
        /// </summary>
        [Fact]
        public void ClutchesLeaveOutDisconnectedPlayers()
        {
            var participants = WithStats(new[]
            {
                Participant(1, "a1", Blue),
                Participant(2, "a2", Blue),
                Participant(3, "a3", Blue),
                Participant(4, "b1", Red),
                Participant(5, "b2", Red),
            });
            var roundStats = new[] { RoundStat(0, "a1"), RoundStat(0, "a2"), RoundStat(0, "b1"), RoundStat(0, "b2") };
            var kills = new[]
            {
                Kill(0, 1000, "b1", "a2"),
                Kill(0, 2000, "a1", "b1"),
                Kill(0, 3000, "a1", "b2"),
            };

            ValGameAdvancedStatCalculator.ComputeAll(participants, new[] { Round(0, Blue) }, kills, roundStats, Competitive);

            Assert.Equal(1, participants[0].Stats!.Clutch1v2Won);
        }

        /// <summary>
        /// Without round stats every participant is taken as present, and a clutch lost counts as an attempt only.
        /// </summary>
        [Fact]
        public void ClutchesWithoutRoundStats()
        {
            var participants = WithStats(TwoByTwo());
            var kills = new[]
            {
                Kill(0, 1000, "b1", "a2"),
                Kill(0, 2000, "b1", "a1"),
            };

            ValGameAdvancedStatCalculator.ComputeAll(participants, new[] { Round(0, Red) }, kills, Array.Empty<ValGameRoundPlayerStat>(), Competitive);

            var a1 = participants[0].Stats!;
            Assert.Equal(1, a1.ClutchAttempts);
            Assert.Equal(0, a1.Clutch1v2Won);
        }

        /// <summary>
        /// Kill distances read the player's own kills that have a distance, self-kills left out.
        /// </summary>
        [Fact]
        public void KillDistances()
        {
            var participants = WithStats(TwoByTwo());
            var kills = new[]
            {
                Kill(0, 1000, "a1", "b1"),
                Kill(0, 2000, "a1", "b2"),
                Kill(1, 1000, "a1", "b1"),
                Kill(1, 2000, "a1", "a1"),
            };
            kills[0].DistanceMeters = 10.04;
            kills[1].DistanceMeters = 20.0;
            kills[3].DistanceMeters = 99;

            ValGameAdvancedStatCalculator.ComputeAll(participants, Rounds(2), kills, Array.Empty<ValGameRoundPlayerStat>(), Competitive);

            var a1 = participants[0].Stats!;
            Assert.NotNull(a1.AverageKillDistanceMeters);
            Assert.Equal(15.0, a1.AverageKillDistanceMeters.Value, 10);
            Assert.NotNull(a1.LongestKillDistanceMeters);
            Assert.Equal(20.0, a1.LongestKillDistanceMeters.Value, 10);
            Assert.Null(participants[1].Stats!.AverageKillDistanceMeters);
            Assert.Null(participants[1].Stats!.LongestKillDistanceMeters);
        }

        /// <summary>
        /// A participant without base stats is skipped.
        /// </summary>
        [Fact]
        public void SkipsParticipantsWithoutStats()
        {
            var participants = TwoByTwo();
            var kills = new[] { Kill(0, 1000, "a1", "b1") };

            ValGameAdvancedStatCalculator.ComputeAll(participants, Rounds(1), kills, Array.Empty<ValGameRoundPlayerStat>(), Competitive);

            Assert.All(participants, p => Assert.Null(p.Stats));
        }

        private static ValGameParticipant[] TwoByTwo()
        {
            return new[]
            {
                Participant(1, "a1", Blue),
                Participant(2, "a2", Blue),
                Participant(3, "b1", Red),
                Participant(4, "b2", Red),
            };
        }

        private static ValGameParticipant[] WithStats(ValGameParticipant[] participants)
        {
            foreach (var participant in participants)
            {
                participant.Stats = new ValGameParticipantStat();
            }

            return participants;
        }

        private static void SetRound(ValGameRound round, string attacker, string winner)
        {
            round.AttackingTeam = attacker;
            round.WinningTeam = winner;
        }
    }
}
