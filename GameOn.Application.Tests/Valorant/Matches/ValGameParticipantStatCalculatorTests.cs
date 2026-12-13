// <copyright file="ValGameParticipantStatCalculatorTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Valorant.Matches
{
    using GameOn.Application.Valorant.Matches.Services;
    using GameOn.Domain;
    using Xunit;
    using static GameOn.Application.Tests.Valorant.Matches.ValMatchTestData;

    /// <summary>
    /// The derived stats of a participation (ACS, ADR, KAST, first kills, multi-kills, rating) and the MVP and
    /// ACE of a match.
    /// </summary>
    public class ValGameParticipantStatCalculatorTests
    {
        private const int Precision = 10;

        /// <summary>
        /// Per-round rates divide by the rounds of the match, ratios guard against zero deaths, the kill
        /// participation reads the kills of the whole team.
        /// </summary>
        [Fact]
        public void RatesOfAParticipation()
        {
            var a1 = Participant(1, "a1", Blue);
            a1.Score = 1000;
            a1.Kills = 6;
            a1.Deaths = 2;
            a1.Assists = 4;
            a1.DamageDealt = 600;
            a1.DamageReceived = 400;
            a1.Headshots = 3;
            a1.Bodyshots = 6;
            a1.Legshots = 1;
            a1.SpentOverall = 8000;
            var a2 = Participant(2, "a2", Blue);
            a2.Kills = 14;
            var b1 = Participant(3, "b1", Red);
            b1.Kills = 2;
            b1.Assists = 1;

            ValGameParticipantStatCalculator.ComputeAll(new[] { a1, a2, b1 }, Rounds(4), Array.Empty<ValGameKill>());

            var stat = a1.Stats!;
            Assert.Equal(1, stat.ValGameParticipantId);
            Assert.Equal(4, stat.RoundsPlayed);
            Assert.Equal(250, stat.Acs, Precision);
            Assert.Equal(150, stat.Adr, Precision);
            Assert.Equal(50, stat.DamageDeltaPerRound, Precision);
            Assert.Equal(30, stat.HeadshotPercent, Precision);
            Assert.Equal(5, stat.Kda, Precision);
            Assert.Equal(3, stat.KdRatio, Precision);
            Assert.Equal(50, stat.KillParticipationPercent, Precision);
            Assert.Equal(75, stat.EconRating, Precision);

            // No death, no shot, nothing spent.
            var guarded = b1.Stats!;
            Assert.Equal(3, guarded.Kda, Precision);
            Assert.Equal(2, guarded.KdRatio, Precision);
            Assert.Equal(0, guarded.HeadshotPercent, Precision);
            Assert.Equal(0, guarded.EconRating, Precision);
        }

        /// <summary>
        /// A participant without a team has no kill participation.
        /// </summary>
        [Fact]
        public void NoKillParticipationWithoutTeam()
        {
            var alone = Participant(1, "a1", null);
            alone.Kills = 5;

            ValGameParticipantStatCalculator.ComputeAll(new[] { alone }, Rounds(2), Array.Empty<ValGameKill>());

            Assert.Equal(0, alone.Stats!.KillParticipationPercent, Precision);
        }

        /// <summary>
        /// The first kill of a round is the earliest kill of an enemy: deaths to the world and self-kills are
        /// skipped, PUUIDs compared without case.
        /// </summary>
        [Fact]
        public void FirstKillsAndDeaths()
        {
            var participants = new[] { Participant(1, "a1", Blue), Participant(2, "a2", Blue), Participant(3, "b1", Red), Participant(4, "b2", Red) };
            var kills = new[]
            {
                Kill(0, 4000, "b2", "a1"),
                Kill(0, 3000, "a1", "b1"),
                Kill(0, 2000, "b2", "b2"),
                Kill(0, 1000, null, "a2"),
                Kill(1, 500, "B1", "A2"),
            };

            ValGameParticipantStatCalculator.ComputeAll(participants, Rounds(2), kills);

            Assert.Equal(new[] { 1, 0, 1, 0 }, participants.Select(p => p.Stats!.FirstKills));
            Assert.Equal(new[] { 0, 1, 1, 0 }, participants.Select(p => p.Stats!.FirstDeaths));
        }

        /// <summary>
        /// Multi-kills count the enemies killed in one round, self-kills left out; melee kills are read off the
        /// weapon type or name.
        /// </summary>
        [Fact]
        public void MultiKillsAndKnifeKills()
        {
            var a1 = Participant(1, "a1", Blue);
            var kills = new List<ValGameKill>();

            void KillsInRound(int round, int count)
            {
                for (var i = 0; i < count; i++)
                {
                    kills.Add(Kill(round, 1000 + i, "a1", $"b{i + 1}"));
                }
            }

            KillsInRound(0, 2);
            KillsInRound(1, 3);
            KillsInRound(2, 4);
            KillsInRound(3, 5);
            KillsInRound(4, 1);
            KillsInRound(5, 2);

            // A self-kill does not turn one kill into a double kill, nor a double kill into a triple one.
            kills.Add(Kill(4, 9000, "a1", "a1"));
            kills.Add(Kill(5, 9000, "a1", "a1"));

            kills[0].WeaponType = "Melee";
            kills[1].WeaponName = "MELEE";

            ValGameParticipantStatCalculator.ComputeAll(new[] { a1, Participant(2, "b1", Red) }, Rounds(6), kills);

            var stat = a1.Stats!;
            Assert.Equal(2, stat.DoubleKills);
            Assert.Equal(1, stat.TripleKills);
            Assert.Equal(1, stat.QuadraKills);
            Assert.Equal(1, stat.Aces);
            Assert.Equal(2, stat.KnifeKills);
        }

        /// <summary>
        /// KAST counts the rounds with a kill, an assist, a survival or a death traded within five seconds.
        /// </summary>
        [Fact]
        public void KastCountsKillAssistSurvivalAndTrade()
        {
            var a1 = Participant(1, "a1", Blue);
            var kills = new List<ValGameKill>
            {
                // Round 0: a kill, then an untraded death.
                Kill(0, 1000, "a1", "b1"),
                Kill(0, 2000, "b2", "a1"),

                // Round 1: an assist, then an untraded death.
                Kill(1, 500, "a2", "b2"),
                Kill(1, 1000, "b1", "a1"),

                // Round 2: survived. Round 3: traded at the edge of the window. Round 4: traded too late.
                Kill(3, 1000, "b1", "a1"),
                Kill(3, 6000, "a2", "b1"),
                Kill(4, 1000, "b1", "a1"),
                Kill(4, 6001, "a2", "b1"),
            };
            kills[2].AssistantPuuids = "x, A1";

            var participants = new[] { a1, Participant(2, "a2", Blue), Participant(3, "b1", Red), Participant(4, "b2", Red) };
            ValGameParticipantStatCalculator.ComputeAll(participants, Rounds(5), kills);

            Assert.Equal(80, a1.Stats!.KastPercent, Precision);
        }

        /// <summary>
        /// A death is traded only when a teammate of the victim kills the killer, as the trade stats count it:
        /// the killer dying to their own teammate or to the world does not save the round.
        /// </summary>
        [Fact]
        public void KastTradeNeedsATeammateOfTheVictim()
        {
            var a1 = Participant(1, "a1", Blue);
            var kills = new List<ValGameKill>
            {
                // Round 0: the killer dies to their own teammate. Round 1: to the world. Round 2: to a teammate of a1.
                Kill(0, 1000, "b1", "a1"),
                Kill(0, 2000, "b2", "b1"),
                Kill(1, 1000, "b1", "a1"),
                Kill(1, 2000, null, "b1"),
                Kill(2, 1000, "b1", "a1"),
                Kill(2, 2000, "a2", "b1"),
            };

            var participants = new[] { a1, Participant(2, "a2", Blue), Participant(3, "b1", Red), Participant(4, "b2", Red) };
            ValGameParticipantStatCalculator.ComputeAll(participants, Rounds(3), kills);

            Assert.Equal(33.3, a1.Stats!.KastPercent, Precision);
        }

        /// <summary>
        /// Riot's ace ceremony makes an ace even when the kill timeline of the round lost some kills.
        /// </summary>
        [Fact]
        public void AceCeremonyWinsOverAShortTimeline()
        {
            var a1 = Participant(1, "a1", Blue);
            var rounds = Rounds(1);
            rounds[0].Ceremony = "CeremonyAce";
            rounds[0].CeremonyPlayerPuuid = "A1";
            var kills = new[] { Kill(0, 1000, "a1", "b1"), Kill(0, 2000, "a1", "b2"), Kill(0, 3000, "a1", "b3") };

            ValGameParticipantStatCalculator.ComputeAll(new[] { a1, Participant(2, "b1", Red) }, rounds, kills);

            Assert.Equal(1, a1.Stats!.Aces);
            Assert.Equal(0, a1.Stats.TripleKills);
        }

        /// <summary>
        /// A clutch counts when the round's clutch ceremony names the player and their team won it; plants and
        /// defuses are counted per player.
        /// </summary>
        [Fact]
        public void ClutchesPlantsAndDefuses()
        {
            var a1 = Participant(1, "a1", Blue);
            var b1 = Participant(2, "b1", Red);
            var rounds = Rounds(4);
            rounds[0].WinningTeam = "blue";
            rounds[0].Ceremony = "CeremonyClutch";
            rounds[0].CeremonyPlayerPuuid = "A1";
            rounds[1].WinningTeam = Red;
            rounds[1].Ceremony = "CeremonyClutch";
            rounds[1].CeremonyPlayerPuuid = "a1";
            rounds[2].PlantPlayerPuuid = "a1";
            rounds[3].PlantPlayerPuuid = "a1";
            rounds[3].DefusePlayerPuuid = "b1";

            ValGameParticipantStatCalculator.ComputeAll(new[] { a1, b1 }, rounds, Array.Empty<ValGameKill>());

            Assert.Equal(1, a1.Stats!.ClutchesWon);
            Assert.Equal(2, a1.Stats.SpikePlants);
            Assert.Equal(0, a1.Stats.SpikeDefuses);
            Assert.Equal(1, b1.Stats!.SpikeDefuses);
            Assert.Equal(0, b1.Stats.ClutchesWon);
        }

        /// <summary>
        /// The rating weighs ACS, ADR, KAST, KDA, entry and headshots on ten, plus 0.4 for a win.
        /// </summary>
        [Fact]
        public void RatingAddsTheWinBonus()
        {
            // ACS 150 and ADR 90 (half of each scale), KAST 100 %, no kill, no first kill or death, no shot.
            var winner = Participant(1, "a1", Blue, win: true);
            winner.Score = 150;
            winner.DamageDealt = 90;
            var loser = Participant(2, "b1", Red, win: false);
            loser.Score = 150;
            loser.DamageDealt = 90;

            ValGameParticipantStatCalculator.ComputeAll(new[] { winner, loser }, Rounds(1), Array.Empty<ValGameKill>());

            Assert.Equal(5, loser.Stats!.Rating, Precision);
            Assert.Equal(5.4, winner.Stats!.Rating, Precision);
        }

        /// <summary>
        /// The rating never goes above ten, win bonus included.
        /// </summary>
        [Fact]
        public void RatingIsCappedAtTen()
        {
            var star = Participant(1, "a1", Blue, win: true);
            star.Score = 5000;
            star.DamageDealt = 5000;
            star.Kills = 5;
            star.Headshots = 5;
            var kills = Enumerable.Range(0, 5).Select(r => Kill(r, 1000, "a1", "b1")).ToList();

            ValGameParticipantStatCalculator.ComputeAll(new[] { star, Participant(2, "b1", Red) }, Rounds(5), kills);

            Assert.Equal(10, star.Stats!.Rating, Precision);
        }

        /// <summary>
        /// A recomputation updates the stats row already attached rather than replacing it.
        /// </summary>
        [Fact]
        public void RecomputationKeepsTheRow()
        {
            var a1 = Participant(7, "a1", Blue);
            var existing = new ValGameParticipantStat { Aces = 9, ValGameParticipantId = 0 };
            a1.Stats = existing;

            ValGameParticipantStatCalculator.ComputeAll(new[] { a1 }, Rounds(3), Array.Empty<ValGameKill>());

            Assert.Same(existing, a1.Stats);
            Assert.Equal(0, existing.Aces);
            Assert.Equal(7, existing.ValGameParticipantId);
            Assert.Equal(3, existing.RoundsPlayed);
        }

        /// <summary>
        /// No MVP nor ACE for a remake or a game without a winner.
        /// </summary>
        /// <param name="winningTeamId">Winning team.</param>
        /// <param name="isRemake">Whether the match was a remake.</param>
        [Theory]
        [InlineData(Blue, true)]
        [InlineData(null, false)]
        [InlineData("  ", false)]
        public void NoMvpWithoutAWinner(string? winningTeamId, bool isRemake)
        {
            var participants = new[] { Rated(1, Blue, 8), Rated(2, Red, 7) };

            var (mvp, ace) = ValGameParticipantStatCalculator.DetermineMvpAndAce(participants, winningTeamId, isRemake);

            Assert.Null(mvp);
            Assert.Null(ace);
        }

        /// <summary>
        /// The MVP is the best rating of the winning team, the ACE the best of the losing one; team IDs are compared
        /// without case.
        /// </summary>
        [Fact]
        public void MvpWinsAceLoses()
        {
            var participants = new[]
            {
                Rated(1, Blue, 6.5),
                Rated(2, Blue, 7.2),
                Rated(3, Red, 9.1),
                Rated(4, Red, 4.0),
            };

            var (mvp, ace) = ValGameParticipantStatCalculator.DetermineMvpAndAce(participants, "blue", isRemake: false);

            Assert.Equal(2, mvp);
            Assert.Equal(3, ace);
        }

        /// <summary>
        /// Ties on the rating are broken by score, then kills.
        /// </summary>
        [Fact]
        public void MvpTiesBrokenByScoreThenKills()
        {
            var participants = new[]
            {
                Rated(1, Blue, 7, score: 4000, kills: 20),
                Rated(2, Blue, 7, score: 4500, kills: 10),
                Rated(3, Red, 6, score: 3000, kills: 12),
                Rated(4, Red, 6, score: 3000, kills: 15),
            };

            var (mvp, ace) = ValGameParticipantStatCalculator.DetermineMvpAndAce(participants, Blue, isRemake: false);

            Assert.Equal(2, mvp);
            Assert.Equal(4, ace);
        }

        /// <summary>
        /// Participants without stats are never chosen.
        /// </summary>
        [Fact]
        public void MvpNeedsStats()
        {
            var unrated = Participant(2, "b1", Red);
            unrated.Score = 9000;
            var participants = new[] { Rated(1, Blue, 5), unrated };

            var (mvp, ace) = ValGameParticipantStatCalculator.DetermineMvpAndAce(participants, Blue, isRemake: false);

            Assert.Equal(1, mvp);
            Assert.Null(ace);
        }

        private static ValGameParticipant Rated(int id, string team, double rating, int score = 0, int kills = 0)
        {
            var participant = Participant(id, $"p{id}", team);
            participant.Score = score;
            participant.Kills = kills;
            participant.Stats = new ValGameParticipantStat { Rating = rating };

            return participant;
        }
    }
}
