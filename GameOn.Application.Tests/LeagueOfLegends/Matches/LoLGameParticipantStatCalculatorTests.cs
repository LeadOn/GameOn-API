// <copyright file="LoLGameParticipantStatCalculatorTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Matches
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// Role-aware v2 LoL match rating, five pillar sub-scores, graceful degradation on customs and ARAM,
    /// and deterministic MVP/ACE selection.
    /// </summary>
    public class LoLGameParticipantStatCalculatorTests
    {
        private const string RiftMap = "Summoner's Rift";
        private const string AramMap = "Howling Abyss";

        /// <summary>
        /// An active carry with four deaths beats a passive zero-death KDA player on both combat and overall rating.
        /// </summary>
        [Fact]
        public void ActiveCarryBeatsPassiveZeroDeathKdaPlayer()
        {
            var carry = Player(1, "carry", 100, "MIDDLE", win: true, k: 16, d: 4, a: 8, vision: 27, dmg: 33000, dt: 22000, gold: 16200, cs: 246, cc: 18);
            carry.Challenges = Challenges(kda: 6.0f, kp: 0.686f, dmgShare: 0.36f, dtShare: 0.20f, visPm: 0.90f, turrets: 4, plates: 3, dragons: 2, barons: 1);

            var passive = Player(2, "passive", 100, "BOTTOM", win: true, k: 3, d: 0, a: 9, vision: 21, dmg: 15600, dt: 9000, gold: 12600, cs: 210, cc: 5);
            passive.Challenges = Challenges(kda: 12.0f, kp: 0.343f, dmgShare: 0.18f, dtShare: 0.10f, visPm: 0.70f, turrets: 2, plates: 1, dragons: 1);

            var (participants, frames) = BuildStandardMatch(
                blueOverrides: new[] { carry, passive },
                laneGoldAt14: new Dictionary<string, (int Gold, int Xp, int Cs)>
                {
                    ["carry"] = (6200, 6600, 125),
                    ["red_MIDDLE"] = (4600, 5500, 103),
                    ["passive"] = (4800, 5000, 105),
                    ["red_BOTTOM"] = (5000, 5100, 110),
                });

            LoLGameParticipantStatCalculator.ComputeAll(participants, frames, RiftMap);

            Assert.True(carry.Stats!.CombatScore > passive.Stats!.CombatScore, $"Expected carry combat ({carry.Stats.CombatScore}) > passive ({passive.Stats.CombatScore}).");
            Assert.True(carry.Stats.Rating > passive.Stats.Rating + 2.5, $"Expected carry rating ({carry.Stats.Rating}) to crush passive ({passive.Stats.Rating}).");
            Assert.InRange(carry.Stats.Rating, 8.0, 9.6);
            Assert.InRange(passive.Stats.Rating, 3.5, 6.0);
        }

        /// <summary>
        /// An enchanter support with high heals/shields, vision, and assists competes for MVP even with low damage and gold.
        /// </summary>
        [Fact]
        public void EnchanterSupportCanWinMvp()
        {
            var lulu = Player(1, "lulu", 100, "UTILITY", win: true, k: 1, d: 1, a: 24, vision: 84, dmg: 6300, dt: 11000, gold: 8700, cs: 30, cc: 32);
            lulu.Challenges = Challenges(kda: 25.0f, kp: 0.833f, dmgShare: 0.07f, dtShare: 0.11f, visPm: 2.80f, healShield: 11000f, saves: 2, turrets: 3, plates: 2, dragons: 3, barons: 1);

            var (participants, frames) = BuildStandardMatch(
                blueOverrides: new[] { lulu },
                laneGoldAt14: new Dictionary<string, (int Gold, int Xp, int Cs)>
                {
                    ["lulu"] = (3900, 4200, 15),
                    ["red_UTILITY"] = (3400, 3800, 15),
                });

            LoLGameParticipantStatCalculator.ComputeAll(participants, frames, RiftMap);
            var (mvp, _) = LoLGameParticipantStatCalculator.DetermineMvpAndAce(participants, winningTeamId: 100, isRemake: false);

            Assert.Equal(lulu.Id, mvp);
            Assert.True(lulu.Stats!.Rating >= 8.0, $"Expected dominant enchanter rating >= 8.0, got {lulu.Stats.Rating}.");
            Assert.True(lulu.Stats.ImpactScore >= 6.5, $"Expected enchanter impact >= 6.5, got {lulu.Stats.ImpactScore}.");
            Assert.True(lulu.Stats.MacroScore >= 7.5, $"Expected enchanter macro >= 7.5, got {lulu.Stats.MacroScore}.");
        }

        /// <summary>
        /// A frontline tank top scores high via damage absorption and crowd control without needing carry damage,
        /// whereas an inting ADC who takes heavy damage by dying repeatedly cannot exploit the frontline channel.
        /// </summary>
        [Fact]
        public void FrontlineTankIsRewardedAndIntingAdcCannotExploitFrontline()
        {
            var ornn = Player(1, "ornn", 100, "TOP", win: true, k: 2, d: 2, a: 19, vision: 24, dmg: 12900, dt: 38000, gold: 11400, cs: 195, cc: 52);
            ornn.Challenges = Challenges(kda: 10.5f, kp: 0.70f, dmgShare: 0.14f, dtShare: 0.35f, visPm: 0.80f, turrets: 3, plates: 1, dragons: 3, barons: 1);

            var intingAdc = Player(2, "int_adc", 100, "BOTTOM", win: true, k: 1, d: 10, a: 4, vision: 12, dmg: 11000, dt: 24000, gold: 9800, cs: 155, cc: 4);
            intingAdc.Challenges = Challenges(kda: 0.5f, kp: 0.167f, dmgShare: 0.12f, dtShare: 0.23f, visPm: 0.40f, turrets: 1);

            var (participants, frames) = BuildStandardMatch(blueOverrides: new[] { ornn, intingAdc });

            LoLGameParticipantStatCalculator.ComputeAll(participants, frames, RiftMap);

            Assert.True(ornn.Stats!.ImpactScore >= 7.0, $"Expected tank top impact >= 7.0, got {ornn.Stats.ImpactScore}.");
            Assert.True(ornn.Stats.Rating >= 7.0, $"Expected tank top rating >= 7.0, got {ornn.Stats.Rating}.");
            Assert.True(intingAdc.Stats!.ImpactScore <= 3.5, $"Expected inting ADC impact <= 3.5, got {intingAdc.Stats.ImpactScore}.");
            Assert.True(intingAdc.Stats.Rating <= 4.0, $"Expected inting ADC rating <= 4.0, got {intingAdc.Stats.Rating}.");
        }

        /// <summary>
        /// An objective-focused jungler and a turret-destroying splitpusher are both rewarded by their role's macro weights.
        /// </summary>
        [Fact]
        public void ObjectiveJunglerAndSplitpusherTopAreRewarded()
        {
            var jungler = Player(1, "jgl", 100, "JUNGLE", win: true, k: 7, d: 2, a: 15, vision: 40, dmg: 18600, dt: 27000, gold: 13500, cs: 204, cc: 30);
            jungler.Challenges = Challenges(kda: 11.0f, kp: 0.733f, dmgShare: 0.20f, dtShare: 0.24f, visPm: 1.33f, turrets: 3, plates: 1, dragons: 4, barons: 1, heralds: 1, grubs: 3);

            var yorick = Player(2, "yorick", 100, "TOP", win: true, k: 5, d: 3, a: 4, vision: 24, dmg: 20400, dt: 28000, gold: 15300, cs: 264, cc: 12);
            yorick.Challenges = Challenges(kda: 3.0f, kp: 0.30f, dmgShare: 0.22f, dtShare: 0.26f, visPm: 0.80f, turrets: 7, plates: 5, soloTurrets: 2, dragons: 1, heralds: 1);

            var (participants, frames) = BuildStandardMatch(
                blueOverrides: new[] { jungler, yorick },
                laneGoldAt14: new Dictionary<string, (int Gold, int Xp, int Cs)>
                {
                    ["jgl"] = (5800, 6100, 95),
                    ["red_JUNGLE"] = (4600, 5200, 77),
                    ["yorick"] = (6500, 6900, 135),
                    ["red_TOP"] = (4400, 5400, 90),
                });

            LoLGameParticipantStatCalculator.ComputeAll(participants, frames, RiftMap);

            Assert.True(jungler.Stats!.MacroScore >= 7.5, $"Expected objective jungler macro >= 7.5, got {jungler.Stats.MacroScore}.");
            Assert.True(jungler.Stats.Rating >= 7.8, $"Expected objective jungler rating >= 7.8, got {jungler.Stats.Rating}.");
            Assert.True(yorick.Stats!.MacroScore >= 7.0, $"Expected splitpusher macro >= 7.0, got {yorick.Stats.MacroScore}.");
            Assert.True(yorick.Stats.LaneScore >= 8.5, $"Expected splitpusher lane >= 8.5, got {yorick.Stats.LaneScore}.");
            Assert.True(yorick.Stats.Rating >= 7.0, $"Expected splitpusher rating >= 7.0, got {yorick.Stats.Rating}.");
        }

        /// <summary>
        /// A dominant carry on the losing team earns ACE and outscores average players on the winning team.
        /// </summary>
        [Fact]
        public void DominantLosingCarryEarnsAceAndBeatsAverageWinners()
        {
            var aceCarry = Player(6, "ace", 200, "BOTTOM", win: false, k: 15, d: 3, a: 7, vision: 27, dmg: 37500, dt: 19000, gold: 15900, cs: 258, cc: 12);
            aceCarry.Challenges = Challenges(kda: 7.33f, kp: 0.846f, dmgShare: 0.40f, dtShare: 0.14f, visPm: 0.90f, turrets: 3, plates: 2, dragons: 2);

            var (participants, frames) = BuildStandardMatch(
                redOverrides: new[] { aceCarry },
                laneGoldAt14: new Dictionary<string, (int Gold, int Xp, int Cs)>
                {
                    ["ace"] = (6100, 6200, 128),
                    ["blue_BOTTOM"] = (4700, 5300, 104),
                });

            LoLGameParticipantStatCalculator.ComputeAll(participants, frames, RiftMap);
            var (_, ace) = LoLGameParticipantStatCalculator.DetermineMvpAndAce(participants, winningTeamId: 100, isRemake: false);

            var avgBlue = participants.First(p => p.Puuid == "blue_TOP");

            Assert.Equal(aceCarry.Id, ace);
            Assert.True(aceCarry.Stats!.Rating > avgBlue.Stats!.Rating + 1.5, $"Expected 1v9 ACE ({aceCarry.Stats.Rating}) to outscore average winner ({avgBlue.Stats.Rating}).");
        }

        /// <summary>
        /// Two monster carries on the winning team do not saturate at 10.00; the stronger carry keeps a strictly higher rating.
        /// </summary>
        [Fact]
        public void SoftCeilingPreventsTiesAtTen()
        {
            var godlike = Player(1, "god", 100, "MIDDLE", win: true, k: 24, d: 1, a: 12, vision: 36, dmg: 44000, dt: 18000, gold: 19500, cs: 290, cc: 24);
            godlike.Challenges = Challenges(kda: 36.0f, kp: 0.90f, dmgShare: 0.44f, dtShare: 0.18f, visPm: 1.20f, turrets: 6, plates: 5, dragons: 4, barons: 2);

            var great = Player(2, "great", 100, "BOTTOM", win: true, k: 16, d: 2, a: 10, vision: 28, dmg: 31000, dt: 14000, gold: 16800, cs: 260, cc: 10);
            great.Challenges = Challenges(kda: 13.0f, kp: 0.65f, dmgShare: 0.31f, dtShare: 0.14f, visPm: 0.93f, turrets: 4, plates: 3, dragons: 3, barons: 1);

            var (participants, frames) = BuildStandardMatch(
                blueOverrides: new[] { godlike, great },
                laneGoldAt14: new Dictionary<string, (int Gold, int Xp, int Cs)>
                {
                    ["god"] = (7200, 7400, 140),
                    ["red_MIDDLE"] = (4200, 5200, 95),
                    ["great"] = (6300, 6400, 128),
                    ["red_BOTTOM"] = (4600, 5300, 102),
                });

            LoLGameParticipantStatCalculator.ComputeAll(participants, frames, RiftMap);

            Assert.True(godlike.Stats!.Rating < 10.0, $"Expected soft ceiling < 10.0, got {godlike.Stats.Rating}.");
            Assert.True(godlike.Stats.Rating > great.Stats!.Rating, $"Expected godlike ({godlike.Stats.Rating}) > great ({great.Stats.Rating}).");
        }

        /// <summary>
        /// Lane scores between two direct opponents are symmetric around 5.0 (what one gains in lane, the other loses).
        /// </summary>
        [Fact]
        public void DirectLaneScoresAreSymmetricAroundFive()
        {
            var (participants, frames) = BuildStandardMatch(
                laneGoldAt14: new Dictionary<string, (int Gold, int Xp, int Cs)>
                {
                    ["blue_TOP"] = (6000, 6400, 125),
                    ["red_TOP"] = (4500, 5400, 100),
                });

            LoLGameParticipantStatCalculator.ComputeAll(participants, frames, RiftMap);

            var blueTop = participants.First(p => p.Puuid == "blue_TOP");
            var redTop = participants.First(p => p.Puuid == "red_TOP");

            Assert.NotNull(blueTop.Stats!.LaneScore);
            Assert.NotNull(redTop.Stats!.LaneScore);
            Assert.True(blueTop.Stats.LaneScore > 7.5);
            Assert.True(redTop.Stats.LaneScore < 2.5);
            Assert.InRange(blueTop.Stats.LaneScore!.Value + redTop.Stats.LaneScore!.Value, 9.98, 10.02);
        }

        /// <summary>
        /// Dying five times in a 40-death bloodbath does not trigger the excess-death penalty,
        /// whereas dying five times out of 8 total team deaths does.
        /// </summary>
        [Fact]
        public void DeathDisciplineAdaptsToTeamDeathPace()
        {
            var bloodyTarget = Player(1, "target", 100, "MIDDLE", win: true, k: 8, d: 5, a: 8, vision: 20, dmg: 22000, dt: 20000, gold: 13000, cs: 200, cc: 15);
            var bloodyAlly = Player(2, "ally", 100, "TOP", win: true, k: 6, d: 15, a: 6, vision: 15, dmg: 18000, dt: 25000, gold: 11000, cs: 180, cc: 10);
            var (bloodyParticipants, bloodyFrames) = BuildStandardMatch(blueOverrides: new[] { bloodyTarget, bloodyAlly }, defaultBlueDeaths: 7);

            var quietTarget = Player(1, "target", 100, "MIDDLE", win: true, k: 8, d: 5, a: 8, vision: 20, dmg: 22000, dt: 20000, gold: 13000, cs: 200, cc: 15);
            var quietAlly = Player(2, "ally", 100, "TOP", win: true, k: 6, d: 0, a: 6, vision: 15, dmg: 18000, dt: 25000, gold: 11000, cs: 180, cc: 10);
            var (quietParticipants, quietFrames) = BuildStandardMatch(blueOverrides: new[] { quietTarget, quietAlly }, defaultBlueDeaths: 1);

            LoLGameParticipantStatCalculator.ComputeAll(bloodyParticipants, bloodyFrames, RiftMap);
            LoLGameParticipantStatCalculator.ComputeAll(quietParticipants, quietFrames, RiftMap);

            Assert.True(
                bloodyTarget.Stats!.CombatScore > quietTarget.Stats!.CombatScore,
                $"Expected 5 deaths in a bloodbath ({bloodyTarget.Stats.CombatScore}) to score higher than 5/8 team deaths ({quietTarget.Stats.CombatScore}).");
        }

        /// <summary>
        /// A timeline-less custom game preserves its already-stored raw totals during offline recomputation,
        /// omits LaneScore, and falls back to VisionScore for MacroScore without inventing zero objectives.
        /// </summary>
        [Fact]
        public void TimelineLessCustomPreservesStoredTotalsAndDegradesGracefully()
        {
            var customPlayer = new LoLGameParticipant
            {
                Id = 10,
                Puuid = "custom_1",
                TeamId = 100,
                TeamPosition = "UTILITY",
                Win = true,
                Kills = 2,
                Deaths = 2,
                Assists = 18,
                VisionScore = 72,
                Stats = new LoLGameParticipantStat
                {
                    LoLGameParticipantId = 10,
                    GameDurationSeconds = 1800,
                    CreepScore = 35,
                    GoldEarned = 9000,
                    DamageDealtToChampions = 7500,
                    DamageTaken = 16000,
                    TimeCcOthersSeconds = 48,
                    WardsPlaced = 34,
                    WardsKilled = 12,
                },
            };

            var teammate = new LoLGameParticipant
            {
                Id = 11,
                Puuid = "custom_2",
                TeamId = 100,
                TeamPosition = "BOTTOM",
                Win = true,
                Kills = 12,
                Deaths = 4,
                Assists = 8,
                VisionScore = 20,
                Stats = new LoLGameParticipantStat
                {
                    LoLGameParticipantId = 11,
                    GameDurationSeconds = 1800,
                    CreepScore = 220,
                    GoldEarned = 14000,
                    DamageDealtToChampions = 28000,
                    DamageTaken = 14000,
                    TimeCcOthersSeconds = 8,
                    WardsPlaced = 10,
                    WardsKilled = 2,
                },
            };

            LoLGameParticipantStatCalculator.ComputeAll(
                new[] { customPlayer, teammate },
                Array.Empty<LoLGameTimelineFrame>(),
                RiftMap);

            Assert.Equal(9000, customPlayer.Stats.GoldEarned);
            Assert.Equal(34, customPlayer.Stats.WardsPlaced);
            Assert.Equal(12, customPlayer.Stats.WardsKilled);
            Assert.Null(customPlayer.Stats.LaneScore);
            Assert.NotNull(customPlayer.Stats.MacroScore);
            Assert.True(customPlayer.Stats.MacroScore > 6.5);
            Assert.True(customPlayer.Stats.Rating > 6.5);
        }

        /// <summary>
        /// Custom games with timeline objective events credit both killers and assistants on MacroScore.
        /// </summary>
        [Fact]
        public void CustomTimelineObjectiveEventsCreditKillersAndAssists()
        {
            var top = Player(1, "top", 100, "TOP", win: true, k: 6, d: 2, a: 6, vision: 20, dmg: 22000, dt: 24000, gold: 13500, cs: 210, cc: 18);
            var idle = Player(2, "idle", 100, "MIDDLE", win: true, k: 6, d: 2, a: 6, vision: 20, dmg: 22000, dt: 24000, gold: 13500, cs: 210, cc: 18);
            var (participants, frames) = BuildStandardMatch(blueOverrides: new[] { top, idle });

            // Strip challenges to simulate a custom game with timeline events.
            foreach (var p in participants)
            {
                p.Challenges = null;
            }

            var lastFrame = frames.Last();
            lastFrame.LoLGameTimelineEvents.Add(new LoLGameTimelineEvent
            {
                EventType = "BUILDING_KILL",
                BuildingType = "TOWER_BUILDING",
                KillerPUUID = "top",
                LoLGameTimelineEventAssists = new List<LoLGameTimelineEventAssist>(),
            });
            lastFrame.LoLGameTimelineEvents.Add(new LoLGameTimelineEvent
            {
                EventType = "ELITE_MONSTER_KILL",
                MonsterType = "BARON_NASHOR",
                KillerPUUID = "blue_JUNGLE",
                LoLGameTimelineEventAssists = new List<LoLGameTimelineEventAssist>
                {
                    new() { ParticipantPUUID = "top" },
                },
            });

            LoLGameParticipantStatCalculator.ComputeAll(participants, frames, RiftMap);

            Assert.NotNull(top.Stats!.MacroScore);
            Assert.NotNull(idle.Stats!.MacroScore);
            Assert.True(top.Stats.MacroScore > idle.Stats.MacroScore);
        }

        /// <summary>
        /// ARAM games use the roleless profile (no lane score, no vision penalty) while keeping multi-channel impact.
        /// </summary>
        [Fact]
        public void AramUsesRolelessProfileWithoutLaneOrVision()
        {
            var carry = Player(1, "aram_carry", 100, string.Empty, win: true, k: 18, d: 6, a: 20, vision: 0, dmg: 42000, dt: 22000, gold: 14500, cs: 75, cc: 20);
            var tank = Player(2, "aram_tank", 100, string.Empty, win: true, k: 4, d: 5, a: 32, vision: 0, dmg: 16000, dt: 46000, gold: 12800, cs: 40, cc: 65);
            var enemy = Player(3, "aram_enemy", 200, string.Empty, win: false, k: 10, d: 10, a: 14, vision: 0, dmg: 26000, dt: 25000, gold: 12000, cs: 50, cc: 15);

            var durationMs = 18 * 60 * 1000;
            var frames = new List<LoLGameTimelineFrame>
            {
                new()
                {
                    Timestamp = durationMs,
                    LoLGameTimelineFrameParticipants = new List<LoLGameTimelineFrameParticipant>
                    {
                        FramePart("aram_carry", 14500, 75, 42000, 22000, 20000),
                        FramePart("aram_tank", 12800, 40, 16000, 46000, 65000),
                        FramePart("aram_enemy", 12000, 50, 26000, 25000, 15000),
                    },
                    LoLGameTimelineEvents = new List<LoLGameTimelineEvent>(),
                },
            };

            LoLGameParticipantStatCalculator.ComputeAll(new[] { carry, tank, enemy }, frames, AramMap);

            Assert.Null(carry.Stats!.LaneScore);
            Assert.Null(carry.Stats.MacroScore);
            Assert.True(carry.Stats.Rating >= 7.5, $"Expected ARAM carry >= 7.5, got {carry.Stats.Rating}.");
            Assert.True(tank.Stats!.ImpactScore >= 6.5, $"Expected ARAM tank impact >= 6.5, got {tank.Stats.ImpactScore}.");
            Assert.True(tank.Stats.Rating >= 7.0, $"Expected ARAM tank >= 7.0, got {tank.Stats.Rating}.");
        }

        /// <summary>
        /// No MVP or ACE on a remake or a game with no winner.
        /// </summary>
        /// <param name="winningTeamId">Winning team ID.</param>
        /// <param name="isRemake">Whether the match was a remake.</param>
        [Theory]
        [InlineData(null, false)]
        [InlineData(100, true)]
        public void NoMvpOrAceOnRemakeOrMissingWinner(int? winningTeamId, bool isRemake)
        {
            var p1 = new LoLGameParticipant { Id = 1, TeamId = 100, Stats = new LoLGameParticipantStat { Rating = 9.0 } };
            var p2 = new LoLGameParticipant { Id = 2, TeamId = 200, Stats = new LoLGameParticipantStat { Rating = 8.0 } };

            var (mvp, ace) = LoLGameParticipantStatCalculator.DetermineMvpAndAce(new[] { p1, p2 }, winningTeamId, isRemake);

            Assert.Null(mvp);
            Assert.Null(ace);
        }

        /// <summary>
        /// Ties on identical rounded ratings break deterministically by KP, then KDA, then gold — never by roster order.
        /// </summary>
        [Fact]
        public void MvpTiesBreakByKpThenKdaThenGold()
        {
            var firstInList = new LoLGameParticipant
            {
                Id = 1,
                TeamId = 100,
                Stats = new LoLGameParticipantStat { Rating = 8.50, KillParticipationPercent = 55.0, Kda = 5.0, GoldEarned = 14000 },
            };
            var higherKp = new LoLGameParticipant
            {
                Id = 2,
                TeamId = 100,
                Stats = new LoLGameParticipantStat { Rating = 8.50, KillParticipationPercent = 72.0, Kda = 4.0, GoldEarned = 10000 },
            };

            var (mvp, _) = LoLGameParticipantStatCalculator.DetermineMvpAndAce(new[] { firstInList, higherKp }, winningTeamId: 100, isRemake: false);

            Assert.Equal(2, mvp);
        }

        private static LoLGameParticipant Player(
            int id,
            string puuid,
            int teamId,
            string role,
            bool win,
            int k,
            int d,
            int a,
            int vision,
            int dmg,
            int dt,
            int gold,
            int cs,
            int cc)
        {
            return new LoLGameParticipant
            {
                Id = id,
                Puuid = puuid,
                TeamId = teamId,
                TeamPosition = role,
                Win = win,
                Kills = k,
                Deaths = d,
                Assists = a,
                VisionScore = vision,
                Stats = new LoLGameParticipantStat
                {
                    DamageDealtToChampions = dmg,
                    DamageTaken = dt,
                    GoldEarned = gold,
                    CreepScore = cs,
                    TimeCcOthersSeconds = cc,
                },
            };
        }

        private static LoLGameParticipantChallenge Challenges(
            float kda,
            float kp,
            float dmgShare,
            float dtShare,
            float visPm,
            float healShield = 0f,
            int saves = 0,
            int turrets = 2,
            int plates = 1,
            int soloTurrets = 0,
            int dragons = 1,
            int barons = 0,
            int heralds = 0,
            int grubs = 0)
        {
            return new LoLGameParticipantChallenge
            {
                Kda = kda,
                KillParticipation = kp,
                TeamDamagePercentage = dmgShare,
                DamageTakenOnTeamPercentage = dtShare,
                VisionScorePerMinute = visPm,
                EffectiveHealAndShielding = healShield,
                SaveAllyFromDeath = saves,
                TurretTakedowns = turrets,
                TurretPlatesTaken = plates,
                SoloTurretsLategame = soloTurrets,
                DragonTakedowns = dragons,
                BaronTakedowns = barons,
                RiftHeraldTakedowns = heralds,
                VoidMonsterKill = grubs,
            };
        }

        private static LoLGameTimelineFrameParticipant FramePart(
            string puuid,
            int totalGold,
            int cs,
            int dmg,
            int dt,
            int ccMs,
            int xp = 14000)
        {
            return new LoLGameTimelineFrameParticipant
            {
                ParticipantPUUID = puuid,
                TotalGold = totalGold,
                MinionsKilled = cs,
                JungleMinionsKilled = 0,
                TotalDamageDoneToChampions = dmg,
                TotalDamageTaken = dt,
                TimeEnemySpentControlled = ccMs,
                Xp = xp,
            };
        }

        private static (List<LoLGameParticipant> Participants, List<LoLGameTimelineFrame> Frames) BuildStandardMatch(
            LoLGameParticipant[]? blueOverrides = null,
            LoLGameParticipant[]? redOverrides = null,
            Dictionary<string, (int Gold, int Xp, int Cs)>? laneGoldAt14 = null,
            int defaultBlueDeaths = 4)
        {
            var roles = new[] { "TOP", "JUNGLE", "MIDDLE", "BOTTOM", "UTILITY" };
            var blueByRole = (blueOverrides ?? Array.Empty<LoLGameParticipant>()).ToDictionary(p => p.TeamPosition, StringComparer.OrdinalIgnoreCase);
            var redByRole = (redOverrides ?? Array.Empty<LoLGameParticipant>()).ToDictionary(p => p.TeamPosition, StringComparer.OrdinalIgnoreCase);

            var participants = new List<LoLGameParticipant>();
            var nextId = 100;

            foreach (var role in roles)
            {
                if (blueByRole.TryGetValue(role, out var blue))
                {
                    participants.Add(blue);
                }
                else
                {
                    var p = DefaultParticipant(nextId++, $"blue_{role}", 100, role, win: true, deaths: defaultBlueDeaths);
                    participants.Add(p);
                }
            }

            foreach (var role in roles)
            {
                if (redByRole.TryGetValue(role, out var red))
                {
                    participants.Add(red);
                }
                else
                {
                    var p = DefaultParticipant(nextId++, $"red_{role}", 200, role, win: false, deaths: 6);
                    participants.Add(p);
                }
            }

            var frame14Parts = new List<LoLGameTimelineFrameParticipant>();
            var endParts = new List<LoLGameTimelineFrameParticipant>();

            foreach (var p in participants)
            {
                var at14 = laneGoldAt14 is not null && laneGoldAt14.TryGetValue(p.Puuid, out var custom14)
                    ? custom14
                    : (Gold: p.TeamPosition == "UTILITY" ? 3500 : 5000, Xp: p.TeamPosition == "UTILITY" ? 3900 : 5500, Cs: p.TeamPosition == "UTILITY" ? 15 : 105);

                frame14Parts.Add(FramePart(p.Puuid, at14.Gold, at14.Cs, dmg: 0, dt: 0, ccMs: 0, xp: at14.Xp));

                var seed = p.Stats!;
                endParts.Add(FramePart(p.Puuid, seed.GoldEarned, seed.CreepScore, seed.DamageDealtToChampions, seed.DamageTaken, seed.TimeCcOthersSeconds * 1000));

                // Clear seed Stats so ComputeAll produces fresh stats purely from participant + frames.
                p.Stats = null;
            }

            var frames = new List<LoLGameTimelineFrame>
            {
                new()
                {
                    Timestamp = 14 * 60 * 1000,
                    LoLGameTimelineFrameParticipants = frame14Parts,
                    LoLGameTimelineEvents = new List<LoLGameTimelineEvent>(),
                },
                new()
                {
                    Timestamp = 30 * 60 * 1000,
                    LoLGameTimelineFrameParticipants = endParts,
                    LoLGameTimelineEvents = new List<LoLGameTimelineEvent>(),
                },
            };

            return (participants, frames);
        }

        private static LoLGameParticipant DefaultParticipant(int id, string puuid, int teamId, string role, bool win, int deaths)
        {
            var isSupp = role == "UTILITY";
            var p = Player(
                id,
                puuid,
                teamId,
                role,
                win,
                k: isSupp ? 1 : (win ? 5 : 4),
                d: deaths,
                a: isSupp ? 12 : (win ? 7 : 5),
                vision: isSupp ? 57 : 21,
                dmg: isSupp ? 9000 : 21000,
                dt: isSupp ? 16000 : 20000,
                gold: isSupp ? 7800 : (win ? 12600 : 11400),
                cs: isSupp ? 30 : 205,
                cc: isSupp ? 30 : 14);

            p.Challenges = Challenges(
                kda: (p.Kills + p.Assists) / (float)Math.Max(p.Deaths, 1),
                kp: isSupp ? 0.56f : 0.45f,
                dmgShare: isSupp ? 0.11f : 0.22f,
                dtShare: isSupp ? 0.17f : 0.20f,
                visPm: isSupp ? 1.90f : 0.70f,
                turrets: win ? 2 : 1,
                plates: win ? 1 : 0,
                dragons: win ? 2 : 1);

            return p;
        }
    }
}
