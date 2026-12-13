// <copyright file="ValPerformanceMathTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Valorant.Matches
{
    using GameOn.Application.Valorant.Matches.Services;
    using GameOn.Common.DTOs.Valorant;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// The Valorant rates, computed on totals rather than averaged game by game.
    /// </summary>
    public class ValPerformanceMathTests
    {
        private const int Precision = 10;

        /// <summary>
        /// The win rate is a percentage rounded to a tenth, 0 without games.
        /// </summary>
        /// <param name="games">Number of games.</param>
        /// <param name="wins">Number of wins.</param>
        /// <param name="expected">Win rate expected.</param>
        [Theory]
        [InlineData(0, 0, 0)]
        [InlineData(3, 1, 33.3)]
        [InlineData(3, 2, 66.7)]
        [InlineData(4, 4, 100)]
        public void WinRateIsAPercentage(int games, int wins, double expected)
        {
            Assert.Equal(expected, ValPerformanceMath.WinRate(games, wins), Precision);
        }

        /// <summary>
        /// KDA and K/D are read on the totals of every game.
        /// </summary>
        [Fact]
        public void KdaAndKdOnTotals()
        {
            var lines = new[]
            {
                new ValPerformanceLine { Kills = 10, Deaths = 0, Assists = 5 },
                new ValPerformanceLine { Kills = 2, Deaths = 4, Assists = 0 },
            };

            // Game by game it would be (15 + 0.5) / 2 = 7.75.
            Assert.Equal(4.25, ValPerformanceMath.Kda(lines), Precision);
            Assert.Equal(3, ValPerformanceMath.KdRatio(lines), Precision);
        }

        /// <summary>
        /// Without a death, KDA and K/D divide by one; without a line they are 0.
        /// </summary>
        [Fact]
        public void KdaAndKdWithoutDeath()
        {
            var lines = new[] { new ValPerformanceLine { Kills = 5, Deaths = 0, Assists = 3 } };

            Assert.Equal(8, ValPerformanceMath.Kda(lines), Precision);
            Assert.Equal(5, ValPerformanceMath.KdRatio(lines), Precision);
            Assert.Equal(0, ValPerformanceMath.Kda(Array.Empty<ValPerformanceLine>()), Precision);
            Assert.Equal(0, ValPerformanceMath.KdRatio(Array.Empty<ValPerformanceLine>()), Precision);
        }

        /// <summary>
        /// ACS and ADR are the score and damage of every round over the rounds, read only on the lines that have
        /// rounds: a 24-round game weighs more than a 9-round one.
        /// </summary>
        [Fact]
        public void AcsAndAdrOnTotalRounds()
        {
            var lines = new[]
            {
                new ValPerformanceLine { HasStats = true, RoundsPlayed = 24, Score = 6000, DamageDealt = 3600 },
                new ValPerformanceLine { HasStats = true, RoundsPlayed = 9, Score = 900, DamageDealt = 540 },
                new ValPerformanceLine { HasStats = false, RoundsPlayed = 0, Score = 5000, DamageDealt = 5000 },
                new ValPerformanceLine { HasStats = true, RoundsPlayed = 0, Score = 4000, DamageDealt = 4000 },
            };

            // 6,900 / 33 and 4,140 / 33. Game by game the ACS would be (250 + 100) / 2 = 175.
            Assert.Equal(209.1, ValPerformanceMath.Acs(lines), Precision);
            Assert.Equal(125.5, ValPerformanceMath.Adr(lines), Precision);
        }

        /// <summary>
        /// Without a line that has rounds, the per-round rates are 0.
        /// </summary>
        [Fact]
        public void PerRoundRatesWithoutRounds()
        {
            var lines = new[] { new ValPerformanceLine { HasStats = false, Score = 5000, DamageDealt = 3000, KastPercent = 80 } };

            Assert.Equal(0, ValPerformanceMath.Acs(lines), Precision);
            Assert.Equal(0, ValPerformanceMath.Adr(lines), Precision);
            Assert.Equal(0, ValPerformanceMath.KastPercent(lines), Precision);
            Assert.Equal(0, ValPerformanceMath.Acs(Array.Empty<ValPerformanceLine>()), Precision);
        }

        /// <summary>
        /// The headshot percentage reads every shot that hit, not an average of the games.
        /// </summary>
        [Fact]
        public void HeadshotPercentOnEveryShot()
        {
            var lines = new[]
            {
                new ValPerformanceLine { Headshots = 10, Bodyshots = 30, Legshots = 0 },
                new ValPerformanceLine { Headshots = 0, Bodyshots = 9, Legshots = 1 },
            };

            // 10 / 50. Game by game it would be (25 + 0) / 2 = 12.5.
            Assert.Equal(20, ValPerformanceMath.HeadshotPercent(lines), Precision);
            Assert.Equal(0, ValPerformanceMath.HeadshotPercent(new[] { new ValPerformanceLine() }), Precision);
        }

        /// <summary>
        /// KAST weighs each game by its rounds and ignores the lines without rounds.
        /// </summary>
        [Fact]
        public void KastWeighsGamesByRounds()
        {
            var lines = new[]
            {
                new ValPerformanceLine { HasStats = true, RoundsPlayed = 24, KastPercent = 75 },
                new ValPerformanceLine { HasStats = true, RoundsPlayed = 9, KastPercent = 50 },
                new ValPerformanceLine { HasStats = false, RoundsPlayed = 0, KastPercent = 100 },
            };

            // (75 * 24 + 50 * 9) / 33.
            Assert.Equal(68.2, ValPerformanceMath.KastPercent(lines), Precision);
        }

        /// <summary>
        /// A participation loaded without derived stats does not weigh on the per-round rates.
        /// </summary>
        [Fact]
        public void ProjectedLineWithoutStatsDoesNotWeigh()
        {
            var project = ValPerformanceLine.Projection.Compile();
            var withStats = Participation(score: 4000);
            withStats.Stats = new ValGameParticipantStat { RoundsPlayed = 20, KastPercent = 70 };
            var withoutStats = Participation(score: 9000);

            var lines = new[] { project(withStats), project(withoutStats) };

            Assert.True(lines[0].HasStats);
            Assert.False(lines[1].HasStats);
            Assert.Equal(0, lines[1].RoundsPlayed);
            Assert.Equal(200, ValPerformanceMath.Acs(lines), Precision);
            Assert.Equal(70, ValPerformanceMath.KastPercent(lines), Precision);
        }

        /// <summary>
        /// Agents are sorted by games, then win rate; lines without an agent are left out, and the agent ID is the
        /// first one known.
        /// </summary>
        [Fact]
        public void AgentStatsSortedByGamesThenWinRate()
        {
            var lines = new[]
            {
                new ValPerformanceLine { AgentName = "Jett", AgentId = "jett-id", Win = true },
                new ValPerformanceLine { AgentName = "Sova", AgentId = null, Win = true },
                new ValPerformanceLine { AgentName = "Omen", AgentId = null, Win = true },
                new ValPerformanceLine { AgentName = "Jett", AgentId = "jett-id", Win = false },
                new ValPerformanceLine { AgentName = "Sova", AgentId = "sova-id", Win = true },
                new ValPerformanceLine { AgentName = null, Win = true },
                new ValPerformanceLine { AgentName = "   ", Win = true },
            };

            var agents = ValPerformanceMath.AgentStats<ValAgentStatDto>(lines);

            Assert.Equal(new[] { "Sova", "Jett", "Omen" }, agents.Select(x => x.Stat.AgentName));

            var sova = agents[0].Stat;
            Assert.Equal("sova-id", sova.AgentId);
            Assert.Equal("https://media.valorant-api.com/agents/sova-id/displayicon.png", sova.AgentIconUrl);
            Assert.Equal(2, sova.GamesPlayed);
            Assert.Equal(2, sova.Wins);

            var jett = agents[1];
            Assert.Equal(2, jett.Lines.Count);
            Assert.Equal(1, jett.Stat.Wins);
            Assert.Equal(50, jett.Stat.WinRate, Precision);

            var omen = agents[2].Stat;
            Assert.Null(omen.AgentId);
            Assert.Null(omen.AgentIconUrl);
        }

        /// <summary>
        /// Agents tied on games and win rate are sorted by name.
        /// </summary>
        [Fact]
        public void AgentStatsTiesSortedByName()
        {
            var lines = new[]
            {
                new ValPerformanceLine { AgentName = "Viper", Win = true },
                new ValPerformanceLine { AgentName = "Breach", Win = true },
            };

            var agents = ValPerformanceMath.AgentStats<ValCrewAgentStatDto>(lines);

            Assert.Equal(new[] { "Breach", "Viper" }, agents.Select(x => x.Stat.AgentName));
        }

        /// <summary>
        /// An agent's rates are read on the totals of its own games.
        /// </summary>
        [Fact]
        public void AgentStatsRatesOnTotals()
        {
            var lines = new[]
            {
                new ValPerformanceLine { AgentName = "Jett", Kills = 20, Deaths = 10, Assists = 4, HasStats = true, RoundsPlayed = 20, Score = 5000, Headshots = 5, Bodyshots = 15 },
                new ValPerformanceLine { AgentName = "Jett", Kills = 10, Deaths = 20, Assists = 6, HasStats = true, RoundsPlayed = 10, Score = 1000, Headshots = 5, Bodyshots = 5 },
                new ValPerformanceLine { AgentName = "Sage", Kills = 50, Deaths = 1, Assists = 0, HasStats = true, RoundsPlayed = 10, Score = 9000, Headshots = 50 },
            };

            var jett = ValPerformanceMath.AgentStats<ValAgentStatDto>(lines).Single(x => x.Stat.AgentName == "Jett").Stat;

            Assert.Equal(1.33, jett.Kda, Precision);
            Assert.Equal(200, jett.Acs, Precision);
            Assert.Equal(33.3, jett.HeadshotPercent, Precision);
        }

        /// <summary>
        /// A map counts a game once per team, so that several tracked accounts in one team weigh as one game,
        /// while the ACS still reads every participation.
        /// </summary>
        [Fact]
        public void MapStatsCountOneGamePerTeam()
        {
            var lines = new[]
            {
                MapLine("Ascent", "m1", "Blue", win: true, score: 4000),
                MapLine("Ascent", "m1", "Blue", win: true, score: 3000),
                MapLine("Ascent", "m2", "Red", win: false, score: 5000),

                // Two tracked accounts on opposite teams of the same game: one win, one loss.
                MapLine("Ascent", "m3", "Blue", win: true, score: 2000),
                MapLine("Ascent", "m3", "Red", win: false, score: 6000),
            };

            var ascent = Assert.Single(ValPerformanceMath.MapStats(lines));

            Assert.Equal(4, ascent.GamesPlayed);
            Assert.Equal(2, ascent.Wins);
            Assert.Equal(50, ascent.WinRate, Precision);

            // 20,000 over 5 participations of 20 rounds.
            Assert.Equal(200, ascent.Acs, Precision);
        }

        /// <summary>
        /// Maps are sorted by games, then win rate, then name; lines without a map are left out, and the map ID is
        /// the first one known.
        /// </summary>
        [Fact]
        public void MapStatsSortedByGamesThenWinRateThenName()
        {
            var lines = new[]
            {
                MapLine("Haven", "m1", "Blue", win: false, score: 0),
                MapLine("Lotus", "m2", "Blue", win: true, score: 0),
                MapLine("Bind", "m3", "Blue", win: true, score: 0),
                MapLine("Ascent", "m4", "Blue", win: false, score: 0),
                MapLine("Ascent", "m5", "Blue", win: false, score: 0),
                MapLine(null, "m6", "Blue", win: true, score: 0),
                MapLine("  ", "m7", "Blue", win: true, score: 0),
            };
            lines[3].MapId = null;
            lines[4].MapId = "ascent-id";

            var maps = ValPerformanceMath.MapStats(lines);

            Assert.Equal(new[] { "Ascent", "Bind", "Lotus", "Haven" }, maps.Select(x => x.MapName));
            Assert.Equal("ascent-id", maps[0].MapId);
            Assert.Equal("https://media.valorant-api.com/maps/ascent-id/listviewicon.png", maps[0].MapListViewIconUrl);
        }

        /// <summary>
        /// Attack and defense are summed over the games whose sides are resolved.
        /// </summary>
        [Fact]
        public void SidesSumResolvedGames()
        {
            var lines = new[]
            {
                SidedLine(attack: (12, 7, 10, 5, 2400), defense: (12, 5, 8, 0, 1800)),
                SidedLine(attack: (4, 1, 2, 3, 600), defense: (5, 4, 4, 2, 1200)),

                // Half resolved: left out.
                new ValPerformanceLine { AttackRounds = 10, AttackRoundsWon = 10, AttackKills = 30, DefenseRounds = null },
            };

            var (attack, defense) = ValPerformanceMath.Sides(lines);

            Assert.NotNull(attack);
            Assert.Equal(16, attack.Rounds);
            Assert.Equal(8, attack.RoundsWon);
            Assert.Equal(50, attack.RoundWinRatePercent, Precision);
            Assert.Equal(12, attack.Kills);
            Assert.Equal(8, attack.Deaths);
            Assert.Equal(1.5, attack.KdRatio, Precision);
            Assert.Equal(187.5, attack.Acs, Precision);

            Assert.NotNull(defense);
            Assert.Equal(17, defense.Rounds);
            Assert.Equal(9, defense.RoundsWon);
            Assert.Equal(52.9, defense.RoundWinRatePercent, Precision);
            Assert.Equal(12, defense.Kills);
            Assert.Equal(2, defense.Deaths);
            Assert.Equal(6, defense.KdRatio, Precision);
            Assert.Equal(176.5, defense.Acs, Precision);
        }

        /// <summary>
        /// A side without a death divides by one; a side without rounds has no ACS.
        /// </summary>
        [Fact]
        public void SidesGuardZeroDeathsAndRounds()
        {
            var lines = new[] { SidedLine(attack: (0, 0, 0, 0, 0), defense: (12, 5, 8, 0, 1800)) };

            var (attack, defense) = ValPerformanceMath.Sides(lines);

            Assert.NotNull(attack);
            Assert.Equal(0, attack.Acs, Precision);
            Assert.Equal(0, attack.RoundWinRatePercent, Precision);
            Assert.NotNull(defense);
            Assert.Equal(8, defense.KdRatio, Precision);
        }

        /// <summary>
        /// Without any game whose sides are resolved, both sides are null.
        /// </summary>
        [Fact]
        public void SidesNullWithoutResolvedGame()
        {
            var lines = new[]
            {
                new ValPerformanceLine(),
                new ValPerformanceLine { AttackRounds = null, DefenseRounds = 12 },
            };

            var (attack, defense) = ValPerformanceMath.Sides(lines);

            Assert.Null(attack);
            Assert.Null(defense);
        }

        /// <summary>
        /// Buy types are summed over the standard-mode games, the others left out.
        /// </summary>
        [Fact]
        public void BuyTypesSumStandardGames()
        {
            var lines = new[]
            {
                new ValPerformanceLine { PistolRounds = 2, PistolRoundsWon = 1, EcoRounds = 3, EcoRoundsWon = 0, ForceBuyRounds = 4, ForceBuyRoundsWon = 2, FullBuyRounds = 15, FullBuyRoundsWon = 9 },
                new ValPerformanceLine { PistolRounds = 2, PistolRoundsWon = 2, EcoRounds = 1, EcoRoundsWon = 1, ForceBuyRounds = 0, ForceBuyRoundsWon = 0, FullBuyRounds = 6, FullBuyRoundsWon = 3 },

                // Not a standard-mode game: left out.
                new ValPerformanceLine { PistolRounds = null, EcoRounds = 50, EcoRoundsWon = 50 },
            };

            var buys = ValPerformanceMath.BuyTypes(lines);

            Assert.NotNull(buys);
            Assert.Equal(4, buys.PistolRounds);
            Assert.Equal(3, buys.PistolRoundsWon);
            Assert.Equal(75, buys.PistolWinRatePercent, Precision);
            Assert.Equal(4, buys.EcoRounds);
            Assert.Equal(1, buys.EcoRoundsWon);
            Assert.Equal(25, buys.EcoWinRatePercent, Precision);
            Assert.Equal(4, buys.ForceBuyRounds);
            Assert.Equal(2, buys.ForceBuyRoundsWon);
            Assert.Equal(50, buys.ForceBuyWinRatePercent, Precision);
            Assert.Equal(21, buys.FullBuyRounds);
            Assert.Equal(12, buys.FullBuyRoundsWon);
            Assert.Equal(57.1, buys.FullBuyWinRatePercent, Precision);
        }

        /// <summary>
        /// Without any standard-mode game there are no buy types; a buy type never seen has a rate of 0.
        /// </summary>
        [Fact]
        public void BuyTypesWithoutStandardGames()
        {
            Assert.Null(ValPerformanceMath.BuyTypes(new[] { new ValPerformanceLine { EcoRounds = 3 } }));

            var buys = ValPerformanceMath.BuyTypes(new[] { new ValPerformanceLine { PistolRounds = 0 } });

            Assert.NotNull(buys);
            Assert.Equal(0, buys.PistolWinRatePercent, Precision);
            Assert.Equal(0, buys.FullBuyWinRatePercent, Precision);
        }

        /// <summary>
        /// Clutches are summed, the wins being every clutch won whatever the number of opponents.
        /// </summary>
        [Fact]
        public void ClutchesSummed()
        {
            var lines = new[]
            {
                new ValPerformanceLine { ClutchAttempts = 5, Clutch1v1Won = 2, Clutch1v2Won = 1 },
                new ValPerformanceLine { ClutchAttempts = 3, Clutch1v3Won = 1, Clutch1v5Won = 1 },
                new ValPerformanceLine { ClutchAttempts = 0, Clutch1v4Won = 0 },
            };

            var clutches = ValPerformanceMath.Clutches(lines);

            Assert.Equal(8, clutches.Attempts);
            Assert.Equal(5, clutches.Won);
            Assert.Equal(62.5, clutches.WinRatePercent, Precision);
            Assert.Equal(2, clutches.Won1v1);
            Assert.Equal(1, clutches.Won1v2);
            Assert.Equal(1, clutches.Won1v3);
            Assert.Equal(0, clutches.Won1v4);
            Assert.Equal(1, clutches.Won1v5);
            Assert.Equal(0, ValPerformanceMath.Clutches(Array.Empty<ValPerformanceLine>()).WinRatePercent, Precision);
        }

        /// <summary>
        /// Trades only read the games with round stats, deaths included.
        /// </summary>
        [Fact]
        public void TradesReadGamesWithStats()
        {
            var lines = new[]
            {
                new ValPerformanceLine { HasStats = true, Deaths = 10, TradedDeaths = 3, TradeKills = 4 },
                new ValPerformanceLine { HasStats = true, Deaths = 5, TradedDeaths = 2, TradeKills = 1 },
                new ValPerformanceLine { HasStats = false, Deaths = 20 },
            };

            var trades = ValPerformanceMath.Trades(lines);

            Assert.Equal(5, trades.TradeKills);
            Assert.Equal(5, trades.TradedDeaths);
            Assert.Equal(15, trades.Deaths);
            Assert.Equal(33.3, trades.TradedDeathPercent, Precision);
        }

        /// <summary>
        /// Without a death in the games with round stats, the traded death percentage is 0.
        /// </summary>
        [Fact]
        public void TradesWithoutDeath()
        {
            var trades = ValPerformanceMath.Trades(new[] { new ValPerformanceLine { HasStats = false, Deaths = 8, TradedDeaths = 4 } });

            Assert.Equal(0, trades.Deaths);
            Assert.Equal(0, trades.TradedDeaths);
            Assert.Equal(0, trades.TradedDeathPercent, Precision);
        }

        private static ValGameParticipant Participation(int score)
        {
            return new ValGameParticipant
            {
                PlayerId = 1,
                MatchId = "match",
                Score = score,
                Game = new ValGame { MatchId = "match", WinningTeamId = "Blue" },
            };
        }

        private static ValPerformanceLine MapLine(string? map, string matchId, string team, bool win, int score)
        {
            return new ValPerformanceLine
            {
                MapName = map,
                MapId = map is null ? null : $"{map.Trim().ToLowerInvariant()}-id",
                MatchId = matchId,
                TeamId = team,
                Win = win,
                HasStats = true,
                RoundsPlayed = 20,
                Score = score,
            };
        }

        private static ValPerformanceLine SidedLine(
            (int Rounds, int Won, int Kills, int Deaths, int Score) attack,
            (int Rounds, int Won, int Kills, int Deaths, int Score) defense)
        {
            return new ValPerformanceLine
            {
                AttackRounds = attack.Rounds,
                AttackRoundsWon = attack.Won,
                AttackKills = attack.Kills,
                AttackDeaths = attack.Deaths,
                AttackScore = attack.Score,
                DefenseRounds = defense.Rounds,
                DefenseRoundsWon = defense.Won,
                DefenseKills = defense.Kills,
                DefenseDeaths = defense.Deaths,
                DefenseScore = defense.Score,
            };
        }
    }
}
