// <copyright file="LoLGameParticipantStatCalculator.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameOn.Domain;

    /// <summary>
    /// Computes derived <see cref="LoLGameParticipantStat"/> values, the v2 role-aware performance
    /// rating (0 to 10) with its five orthogonal pillar scores, and the match MVP / ACE.
    /// Shared between the Riot import path (<c>UpdateLoLGameCommandHandler</c>), custom game import
    /// (<c>ImportCustomLoLGameCommandHandler</c>), and offline recomputation (<c>RecomputeLoLGameStatsCommandHandler</c>).
    /// </summary>
    public static class LoLGameParticipantStatCalculator
    {
        private const int MinLaneComparisonSeconds = 8 * 60;
        private const int TargetLaneMinuteMs = 14 * 60 * 1000;
        private const int LaneFrameToleranceMs = 90 * 1000;
        private const double ReferenceDurationMinutes = 30.0;
        private const double MinDurationFloorMinutes = 15.0;
        private const double SoftCeilingStart = 9.2;
        private const double SoftCeilingSpan = 0.8;
        private const double SoftCeilingSlope = 1.2;

        private static readonly HashSet<string> StandardRoles = new(StringComparer.OrdinalIgnoreCase)
        {
            "TOP",
            "JUNGLE",
            "MIDDLE",
            "BOTTOM",
            "UTILITY",
        };

        private static readonly Dictionary<string, RoleProfile> RoleProfiles = new(StringComparer.OrdinalIgnoreCase)
        {
            ["TOP"] = new RoleProfile(
                IsRiftRole: true,
                KillWeight: 1.1,
                AssistWeight: 0.9,
                KdaDeathOffset: 2.0,
                KdaMean: 1.9,
                KpMean: 0.45,
                DamageShareMean: 0.20,
                DamageShareSd: 0.060,
                DpmMean: 620.0,
                DpmSd: 220.0,
                DamageTakenShareMean: 0.24,
                AbsorptionMean: 440.0,
                CcPerMinMean: 1.15,
                HealShieldPerMinMean: 160.0,
                GpmMean: 400.0,
                GpmSd: 75.0,
                CsPerMinMean: 6.6,
                CsPerMinSd: 1.3,
                UseCsInEconomy: true,
                VisionPerMinMean: 0.70,
                VisionPerMinSd: 0.28,
                ObjectiveWeightInMacro: 0.70,
                TurretWeightInObjectives: 0.70,
                CombatWeight: 0.25,
                ImpactWeight: 0.25,
                LaneWeight: 0.20,
                EconomyWeight: 0.15,
                MacroWeight: 0.15),
            ["JUNGLE"] = new RoleProfile(
                IsRiftRole: true,
                KillWeight: 1.1,
                AssistWeight: 0.9,
                KdaDeathOffset: 2.0,
                KdaMean: 1.9,
                KpMean: 0.56,
                DamageShareMean: 0.17,
                DamageShareSd: 0.055,
                DpmMean: 520.0,
                DpmSd: 190.0,
                DamageTakenShareMean: 0.24,
                AbsorptionMean: 440.0,
                CcPerMinMean: 1.15,
                HealShieldPerMinMean: 160.0,
                GpmMean: 385.0,
                GpmSd: 70.0,
                CsPerMinMean: 5.8,
                CsPerMinSd: 1.1,
                UseCsInEconomy: true,
                VisionPerMinMean: 0.95,
                VisionPerMinSd: 0.35,
                ObjectiveWeightInMacro: 0.70,
                TurretWeightInObjectives: 0.30,
                CombatWeight: 0.28,
                ImpactWeight: 0.20,
                LaneWeight: 0.15,
                EconomyWeight: 0.12,
                MacroWeight: 0.25),
            ["MIDDLE"] = new RoleProfile(
                IsRiftRole: true,
                KillWeight: 1.1,
                AssistWeight: 0.9,
                KdaDeathOffset: 2.0,
                KdaMean: 1.9,
                KpMean: 0.45,
                DamageShareMean: 0.24,
                DamageShareSd: 0.065,
                DpmMean: 700.0,
                DpmSd: 250.0,
                DamageTakenShareMean: 0.24,
                AbsorptionMean: 440.0,
                CcPerMinMean: 1.15,
                HealShieldPerMinMean: 160.0,
                GpmMean: 410.0,
                GpmSd: 75.0,
                CsPerMinMean: 6.7,
                CsPerMinSd: 1.3,
                UseCsInEconomy: true,
                VisionPerMinMean: 0.70,
                VisionPerMinSd: 0.28,
                ObjectiveWeightInMacro: 0.60,
                TurretWeightInObjectives: 0.50,
                CombatWeight: 0.28,
                ImpactWeight: 0.26,
                LaneWeight: 0.20,
                EconomyWeight: 0.15,
                MacroWeight: 0.11),
            ["BOTTOM"] = new RoleProfile(
                IsRiftRole: true,
                KillWeight: 1.1,
                AssistWeight: 0.9,
                KdaDeathOffset: 2.0,
                KdaMean: 1.9,
                KpMean: 0.45,
                DamageShareMean: 0.25,
                DamageShareSd: 0.065,
                DpmMean: 740.0,
                DpmSd: 260.0,
                DamageTakenShareMean: 0.24,
                AbsorptionMean: 440.0,
                CcPerMinMean: 1.15,
                HealShieldPerMinMean: 160.0,
                GpmMean: 425.0,
                GpmSd: 80.0,
                CsPerMinMean: 7.2,
                CsPerMinSd: 1.4,
                UseCsInEconomy: true,
                VisionPerMinMean: 0.70,
                VisionPerMinSd: 0.28,
                ObjectiveWeightInMacro: 0.60,
                TurretWeightInObjectives: 0.50,
                CombatWeight: 0.28,
                ImpactWeight: 0.30,
                LaneWeight: 0.18,
                EconomyWeight: 0.16,
                MacroWeight: 0.08),
            ["UTILITY"] = new RoleProfile(
                IsRiftRole: true,
                KillWeight: 1.0,
                AssistWeight: 1.0,
                KdaDeathOffset: 2.0,
                KdaMean: 2.1,
                KpMean: 0.56,
                DamageShareMean: 0.12,
                DamageShareSd: 0.055,
                DpmMean: 330.0,
                DpmSd: 150.0,
                DamageTakenShareMean: 0.18,
                AbsorptionMean: 310.0,
                CcPerMinMean: 1.15,
                HealShieldPerMinMean: 160.0,
                GpmMean: 260.0,
                GpmSd: 45.0,
                CsPerMinMean: 1.0,
                CsPerMinSd: 0.5,
                UseCsInEconomy: false,
                VisionPerMinMean: 1.90,
                VisionPerMinSd: 0.55,
                ObjectiveWeightInMacro: 0.30,
                TurretWeightInObjectives: 0.50,
                CombatWeight: 0.30,
                ImpactWeight: 0.25,
                LaneWeight: 0.12,
                EconomyWeight: 0.03,
                MacroWeight: 0.30),
        };

        private static readonly RoleProfile RolelessProfile = new(
            IsRiftRole: false,
            KillWeight: 1.1,
            AssistWeight: 0.9,
            KdaDeathOffset: 3.0,
            KdaMean: 2.2,
            KpMean: 0.62,
            DamageShareMean: 0.20,
            DamageShareSd: 0.065,
            DpmMean: 1150.0,
            DpmSd: 420.0,
            DamageTakenShareMean: 0.22,
            AbsorptionMean: 520.0,
            CcPerMinMean: 1.80,
            HealShieldPerMinMean: 240.0,
            GpmMean: 620.0,
            GpmSd: 110.0,
            CsPerMinMean: 3.5,
            CsPerMinSd: 1.5,
            UseCsInEconomy: false,
            VisionPerMinMean: 0.70,
            VisionPerMinSd: 0.28,
            ObjectiveWeightInMacro: 1.0,
            TurretWeightInObjectives: 1.0,
            CombatWeight: 0.38,
            ImpactWeight: 0.42,
            LaneWeight: 0.0,
            EconomyWeight: 0.12,
            MacroWeight: 0.08);

        /// <summary>
        /// Computes and assigns <see cref="LoLGameParticipant.Stats"/> (derived metrics, five pillar
        /// sub-scores, and overall rating) for every participant in the match.
        /// </summary>
        /// <param name="participants">All participants of the match, with <see cref="LoLGameParticipant.Id"/> populated.</param>
        /// <param name="frames">Timeline frames of the match, with participant snapshots and events when available.</param>
        /// <param name="queueMap">Optional map name from <see cref="LoLQueue.Map"/> (used to distinguish Summoner's Rift from ARAM/Arena).</param>
        /// <param name="endOfGameFrames">Optional end-of-game snapshot per PUUID (used by custom imports whose client timeline lacks damage/CC totals).</param>
        /// <param name="fallbackDurationMs">Optional duration in milliseconds when the match has no timeline frames.</param>
        /// <param name="fallbackWards">Optional ward counts per PUUID when timeline ward events are absent (e.g. custom games).</param>
        public static void ComputeAll(
            IReadOnlyList<LoLGameParticipant> participants,
            IReadOnlyList<LoLGameTimelineFrame> frames,
            string? queueMap = null,
            IReadOnlyDictionary<string, LoLGameTimelineFrameParticipant>? endOfGameFrames = null,
            int? fallbackDurationMs = null,
            IReadOnlyDictionary<string, (int WardsPlaced, int WardsKilled)>? fallbackWards = null)
        {
            if (participants.Count == 0)
            {
                return;
            }

            var lastFrameTimestampMs = frames.Count > 0 ? frames.Max(f => f.Timestamp) : 0;
            var lastFrameParticipants = frames
                .Where(f => f.Timestamp == lastFrameTimestampMs)
                .SelectMany(f => f.LoLGameTimelineFrameParticipants ?? Enumerable.Empty<LoLGameTimelineFrameParticipant>())
                .GroupBy(p => p.ParticipantPUUID)
                .ToDictionary(g => g.Key, g => g.First());

            var events = frames
                .SelectMany(f => f.LoLGameTimelineEvents ?? Enumerable.Empty<LoLGameTimelineEvent>())
                .ToList();

            var wardsPlacedByPuuid = events
                .Where(e => e.EventType == "WARD_PLACED" && e.CreatorPUUID is not null)
                .GroupBy(e => e.CreatorPUUID!)
                .ToDictionary(g => g.Key, g => g.Count());

            var wardsKilledByPuuid = events
                .Where(e => e.EventType == "WARD_KILL" && e.KillerPUUID is not null)
                .GroupBy(e => e.KillerPUUID!)
                .ToDictionary(g => g.Key, g => g.Count());

            var hasWardEvents = wardsPlacedByPuuid.Count > 0 || wardsKilledByPuuid.Count > 0;
            var objectiveEvents = CollectObjectiveEvents(events);
            var hasTimelineObjectiveEvents = objectiveEvents.HasAny;

            // Resolve raw end-of-game totals per participant first so team totals (damage, damage taken,
            // kills, deaths) are accurate even for custom games without timeline frames.
            var resolvedByPuuid = new Dictionary<string, ResolvedTotals>(StringComparer.Ordinal);
            var matchDurationMs = ResolveMatchDurationMs(participants, lastFrameTimestampMs, fallbackDurationMs);

            foreach (var participant in participants)
            {
                var totals = ResolveParticipantTotals(
                    participant,
                    lastFrameParticipants,
                    endOfGameFrames,
                    matchDurationMs,
                    fallbackWards,
                    wardsPlacedByPuuid,
                    wardsKilledByPuuid,
                    hasWardEvents);
                resolvedByPuuid[participant.Puuid] = totals;
            }

            var matchDurationSeconds = matchDurationMs / 1000;
            var durationMinutes = matchDurationMs / 60000.0;

            var allowRiftRoles = string.IsNullOrWhiteSpace(queueMap)
                || queueMap.Contains("Summoner", StringComparison.OrdinalIgnoreCase);

            var laneOpponents = allowRiftRoles
                ? BuildLaneOpponentMap(participants)
                : new Dictionary<string, LoLGameParticipant>(StringComparer.Ordinal);

            var laneFrameByPuuid = BuildLaneSnapshot(frames, matchDurationSeconds);
            var hasMatchVision = participants.Any(p => p.VisionScore > 0 || (p.Challenges is not null && p.Challenges.VisionScorePerMinute > 0));

            var teamTotalsByTeamId = participants
                .GroupBy(p => p.TeamId)
                .ToDictionary(
                    g => g.Key,
                    g => new TeamTotals(
                        Size: g.Count(),
                        Kills: g.Sum(p => p.Kills),
                        Deaths: g.Sum(p => p.Deaths),
                        Damage: g.Sum(p => resolvedByPuuid[p.Puuid].DamageDealtToChampions),
                        DamageTaken: g.Sum(p => resolvedByPuuid[p.Puuid].DamageTaken)));

            foreach (var participant in participants)
            {
                var totals = resolvedByPuuid[participant.Puuid];
                var team = teamTotalsByTeamId[participant.TeamId];
                var role = ResolveRole(participant.TeamPosition, allowRiftRoles);
                var profile = role is not null ? RoleProfiles[role] : RolelessProfile;

                var stat = participant.Stats ?? new LoLGameParticipantStat();
                PopulateBaseStats(stat, participant, totals, team.Kills, matchDurationSeconds, durationMinutes);

                var combat = ComputeCombatPillar(participant, stat, team, profile);
                var impact = ComputeImpactPillar(participant, stat, team, durationMinutes, role, profile);

                laneOpponents.TryGetValue(participant.Puuid, out var opponent);
                var lane = profile.IsRiftRole && opponent is not null
                    ? ComputeLanePillar(participant, opponent, role!, laneFrameByPuuid, durationMinutes)
                    : null;

                var economy = ComputeEconomyPillar(stat, profile);
                var macro = ComputeMacroPillar(
                    participant,
                    durationMinutes,
                    profile,
                    objectiveEvents,
                    hasTimelineObjectiveEvents,
                    hasMatchVision);

                var raw = CombinePillars(profile, combat, impact, lane, economy, macro);
                var baseRating = 0.6 + (9.8 * raw) + (participant.Win ? 0.45 : -0.35);
                var rating = baseRating <= SoftCeilingStart
                    ? baseRating
                    : SoftCeilingStart + (SoftCeilingSpan * Math.Tanh((baseRating - SoftCeilingStart) / SoftCeilingSlope));

                stat.CombatScore = Math.Round(10.0 * combat, 2);
                stat.ImpactScore = Math.Round(10.0 * impact, 2);
                stat.LaneScore = lane.HasValue ? Math.Round(10.0 * lane.Value, 2) : null;
                stat.EconomyScore = Math.Round(10.0 * economy, 2);
                stat.MacroScore = macro.HasValue ? Math.Round(10.0 * macro.Value, 2) : null;
                stat.Rating = Math.Round(Math.Clamp(rating, 0.0, 10.0), 2);
                stat.ComputedOn = DateTime.UtcNow;

                participant.Stats = stat;
            }
        }

        /// <summary>
        /// Determines the MVP (winning team) and ACE (losing team) participants for a match, based on
        /// their already-computed <see cref="LoLGameParticipantStat.Rating"/>. Both are null on a remake,
        /// when there's no winning team, or when ratings aren't computable.
        /// </summary>
        /// <param name="participants">All participants of the match, with <see cref="LoLGameParticipant.Stats"/> already computed.</param>
        /// <param name="winningTeamId">The match's winning team ID, if any.</param>
        /// <param name="isRemake">Whether the match ended in an early surrender for all participants.</param>
        /// <returns>The MVP and ACE participant IDs.</returns>
        public static (int? MvpParticipantId, int? AceParticipantId) DetermineMvpAndAce(
            IReadOnlyList<LoLGameParticipant> participants,
            int? winningTeamId,
            bool isRemake)
        {
            if (isRemake || winningTeamId is null)
            {
                return (null, null);
            }

            var mvp = participants
                .Where(p => p.TeamId == winningTeamId && p.Stats is not null)
                .OrderByDescending(p => p.Stats!.Rating)
                .ThenByDescending(p => p.Stats!.KillParticipationPercent)
                .ThenByDescending(p => p.Stats!.Kda)
                .ThenByDescending(p => p.Stats!.GoldEarned)
                .FirstOrDefault();

            var ace = participants
                .Where(p => p.TeamId != winningTeamId && p.Stats is not null)
                .OrderByDescending(p => p.Stats!.Rating)
                .ThenByDescending(p => p.Stats!.KillParticipationPercent)
                .ThenByDescending(p => p.Stats!.Kda)
                .ThenByDescending(p => p.Stats!.GoldEarned)
                .FirstOrDefault();

            return (mvp?.Id, ace?.Id);
        }

        private static string? ResolveRole(string? teamPosition, bool allowRiftRoles)
        {
            if (!allowRiftRoles || string.IsNullOrWhiteSpace(teamPosition))
            {
                return null;
            }

            var normalized = teamPosition.Trim().ToUpperInvariant();
            return StandardRoles.Contains(normalized) ? normalized : null;
        }

        private static int ResolveMatchDurationMs(
            IReadOnlyList<LoLGameParticipant> participants,
            int lastFrameTimestampMs,
            int? fallbackDurationMs)
        {
            if (lastFrameTimestampMs > 0)
            {
                return lastFrameTimestampMs;
            }

            if (fallbackDurationMs is > 0)
            {
                return fallbackDurationMs.Value;
            }

            var existingSeconds = participants
                .Select(p => p.Stats?.GameDurationSeconds ?? 0)
                .DefaultIfEmpty(0)
                .Max();

            if (existingSeconds > 0)
            {
                return existingSeconds * 1000;
            }

            var challengeSeconds = participants
                .Select(p => (int)Math.Round(p.Challenges?.GameLength ?? 0))
                .DefaultIfEmpty(0)
                .Max();

            return Math.Max(0, challengeSeconds * 1000);
        }

        private static ResolvedTotals ResolveParticipantTotals(
            LoLGameParticipant participant,
            Dictionary<string, LoLGameTimelineFrameParticipant> lastFrameParticipants,
            IReadOnlyDictionary<string, LoLGameTimelineFrameParticipant>? endOfGameFrames,
            int matchDurationMs,
            IReadOnlyDictionary<string, (int WardsPlaced, int WardsKilled)>? fallbackWards,
            Dictionary<string, int> wardsPlacedByPuuid,
            Dictionary<string, int> wardsKilledByPuuid,
            bool hasWardEvents)
        {
            LoLGameTimelineFrameParticipant? snapshot = null;

            if (endOfGameFrames is not null)
            {
                endOfGameFrames.TryGetValue(participant.Puuid, out snapshot);
            }

            if (snapshot is null)
            {
                lastFrameParticipants.TryGetValue(participant.Puuid, out snapshot);
            }

            var existing = participant.Stats;

            // Offline recomputation of a timeline-less custom game must keep the raw end-of-game totals
            // that were saved at import time rather than zeroing them out.
            var useExistingRaw = snapshot is null && existing is not null && (existing.GameDurationSeconds > 0 || existing.GoldEarned > 0 || existing.DamageDealtToChampions > 0);

            int wardsPlaced;
            int wardsKilled;

            if (fallbackWards is not null && fallbackWards.TryGetValue(participant.Puuid, out var customWards))
            {
                wardsPlaced = customWards.WardsPlaced;
                wardsKilled = customWards.WardsKilled;
            }
            else if (hasWardEvents)
            {
                wardsPlaced = wardsPlacedByPuuid.GetValueOrDefault(participant.Puuid);
                wardsKilled = wardsKilledByPuuid.GetValueOrDefault(participant.Puuid);
            }
            else
            {
                wardsPlaced = existing?.WardsPlaced ?? 0;
                wardsKilled = existing?.WardsKilled ?? 0;
            }

            if (useExistingRaw)
            {
                return new ResolvedTotals(
                    CreepScore: existing!.CreepScore,
                    GoldEarned: existing.GoldEarned,
                    DamageDealtToChampions: existing.DamageDealtToChampions,
                    DamageTaken: existing.DamageTaken,
                    PhysicalDamageToChampions: existing.PhysicalDamageToChampions,
                    MagicDamageToChampions: existing.MagicDamageToChampions,
                    TrueDamageToChampions: existing.TrueDamageToChampions,
                    TimeCcOthersSeconds: existing.TimeCcOthersSeconds,
                    WardsPlaced: wardsPlaced,
                    WardsKilled: wardsKilled,
                    DurationMs: existing.GameDurationSeconds > 0 ? existing.GameDurationSeconds * 1000 : matchDurationMs);
            }

            return new ResolvedTotals(
                CreepScore: snapshot is null ? 0 : snapshot.MinionsKilled + snapshot.JungleMinionsKilled,
                GoldEarned: snapshot?.TotalGold ?? 0,
                DamageDealtToChampions: snapshot?.TotalDamageDoneToChampions ?? 0,
                DamageTaken: snapshot?.TotalDamageTaken ?? 0,
                PhysicalDamageToChampions: snapshot?.PhysicalDamageDoneToChampions ?? 0,
                MagicDamageToChampions: snapshot?.MagicDamageDoneToChampions ?? 0,
                TrueDamageToChampions: snapshot?.TrueDamageDoneToChampions ?? 0,
                TimeCcOthersSeconds: snapshot is null ? 0 : (int)Math.Round(snapshot.TimeEnemySpentControlled / 1000.0),
                WardsPlaced: wardsPlaced,
                WardsKilled: wardsKilled,
                DurationMs: matchDurationMs);
        }

        private static void PopulateBaseStats(
            LoLGameParticipantStat stat,
            LoLGameParticipant participant,
            ResolvedTotals totals,
            int teamKills,
            int matchDurationSeconds,
            double durationMinutes)
        {
            var effectiveDurationSeconds = totals.DurationMs > 0 ? totals.DurationMs / 1000 : matchDurationSeconds;
            var effectiveDurationMinutes = totals.DurationMs > 0 ? totals.DurationMs / 60000.0 : durationMinutes;
            var takedowns = participant.Kills + participant.Assists;

            stat.LoLGameParticipantId = participant.Id;
            stat.GameDurationSeconds = effectiveDurationSeconds;
            stat.Kda = participant.Challenges is not null && (participant.Challenges.Kda > 0 || takedowns == 0)
                ? Math.Round(participant.Challenges.Kda, 2)
                : Math.Round(takedowns / (double)Math.Max(participant.Deaths, 1), 2);
            stat.KillParticipationPercent = participant.Challenges is not null && (participant.Challenges.KillParticipation > 0 || takedowns == 0)
                ? Math.Round(100.0 * participant.Challenges.KillParticipation, 1)
                : teamKills > 0 ? Math.Round(100.0 * takedowns / teamKills, 1) : 0;
            stat.CreepScore = totals.CreepScore;
            stat.CsPerMinute = effectiveDurationMinutes > 0 ? Math.Round(totals.CreepScore / effectiveDurationMinutes, 2) : 0;
            stat.GoldEarned = totals.GoldEarned;
            stat.GoldPerMinute = effectiveDurationMinutes > 0 ? Math.Round(totals.GoldEarned / effectiveDurationMinutes, 2) : 0;
            stat.DamageDealtToChampions = totals.DamageDealtToChampions;
            stat.DamagePerMinute = effectiveDurationMinutes > 0 ? Math.Round(totals.DamageDealtToChampions / effectiveDurationMinutes, 2) : 0;
            stat.DamageTaken = totals.DamageTaken;
            stat.WardsPlaced = totals.WardsPlaced;
            stat.WardsKilled = totals.WardsKilled;
            stat.PhysicalDamageToChampions = totals.PhysicalDamageToChampions;
            stat.MagicDamageToChampions = totals.MagicDamageToChampions;
            stat.TrueDamageToChampions = totals.TrueDamageToChampions;
            stat.TimeCcOthersSeconds = totals.TimeCcOthersSeconds;
        }

        private static double ComputeCombatPillar(
            LoLGameParticipant participant,
            LoLGameParticipantStat stat,
            TeamTotals team,
            RoleProfile profile)
        {
            var smoothedKda = ((profile.KillWeight * participant.Kills) + (profile.AssistWeight * participant.Assists))
                / (participant.Deaths + profile.KdaDeathOffset);
            var kdaScore = LogSigmoid(smoothedKda, profile.KdaMean, 0.65);

            var kp = team.Kills > 0 ? Clamp01(stat.KillParticipationPercent / 100.0) : 0.0;
            var kpScore = Sigmoid(kp, profile.KpMean, 0.14);

            // Gate KDA by participation so passive zero-death players cannot outscore active carries.
            var effectiveKda = kdaScore * (0.50 + (0.50 * kpScore));

            // Bayesian-smoothed share of team deaths: only penalizes deaths above the team's average share,
            // avoiding any double reward for zero deaths (already captured by KdaDeathOffset).
            var expectedShare = team.Size > 0 ? 1.0 / team.Size : 0.20;
            var smoothedDeathShare = (participant.Deaths + 1.0) / (team.Deaths + Math.Max(team.Size, 1));
            var excessDeathShare = Math.Max(0.0, smoothedDeathShare - (expectedShare + 0.02));
            var discipline = Math.Max(0.68, 1.0 - (1.15 * excessDeathShare));

            return Clamp01(((0.50 * effectiveKda) + (0.50 * kpScore)) * discipline);
        }

        private static double ComputeImpactPillar(
            LoLGameParticipant participant,
            LoLGameParticipantStat stat,
            TeamTotals team,
            double durationMinutes,
            string? role,
            RoleProfile profile)
        {
            var damageShare = participant.Challenges is not null && participant.Challenges.TeamDamagePercentage > 0
                ? (double)participant.Challenges.TeamDamagePercentage
                : team.Damage > 0 ? (double)stat.DamageDealtToChampions / team.Damage : 0.0;

            var offense = (0.60 * Sigmoid(damageShare, profile.DamageShareMean, profile.DamageShareSd))
                + (0.40 * Sigmoid(stat.DamagePerMinute, profile.DpmMean, profile.DpmSd));

            var damageTakenShare = participant.Challenges is not null && participant.Challenges.DamageTakenOnTeamPercentage > 0
                ? (double)participant.Challenges.DamageTakenOnTeamPercentage
                : team.DamageTaken > 0 ? (double)stat.DamageTaken / team.DamageTaken : 0.0;

            var dtPerMin = durationMinutes > 0 ? stat.DamageTaken / durationMinutes : 0.0;
            var deathsPer10Min = durationMinutes > 0 ? (participant.Deaths / durationMinutes) * 10.0 : participant.Deaths;
            var absorption = dtPerMin / (deathsPer10Min + 0.65);

            var ccPerMin = durationMinutes > 0 ? stat.TimeCcOthersSeconds / durationMinutes : 0.0;
            var ccScore = LogSigmoid(ccPerMin, profile.CcPerMinMean, 0.65);

            var frontline = (0.40 * Sigmoid(damageTakenShare, profile.DamageTakenShareMean, 0.065))
                + (0.35 * LogSigmoid(absorption, profile.AbsorptionMean, 0.55))
                + (0.25 * ccScore);

            double enchanter;

            if (participant.Challenges is not null)
            {
                var healShieldPerMin = durationMinutes > 0 ? participant.Challenges.EffectiveHealAndShielding / durationMinutes : 0.0;
                var healShieldScore = LogSigmoid(healShieldPerMin, profile.HealShieldPerMinMean, 0.65);
                var saveScore = Sigmoid(participant.Challenges.SaveAllyFromDeath, 1.0, 1.2);
                enchanter = (0.65 * healShieldScore) + (0.25 * ccScore) + (0.10 * saveScore);
            }
            else
            {
                // Custom games have no challenges (no heal/shielding data): let utility supports lean on CC
                // without inventing a zero heal score.
                enchanter = string.Equals(role, "UTILITY", StringComparison.OrdinalIgnoreCase)
                    ? 0.85 * ccScore
                    : 0.0;
            }

            return role switch
            {
                "BOTTOM" => Clamp01((0.85 * offense) + (0.15 * Math.Max(offense, enchanter))),
                "MIDDLE" => Clamp01((0.80 * offense) + (0.20 * Math.Max(offense, Math.Max(frontline, enchanter)))),
                "TOP" => Clamp01(Math.Max(offense, frontline)),
                _ => Clamp01(Math.Max(offense, Math.Max(frontline, enchanter))),
            };
        }

        private static double? ComputeLanePillar(
            LoLGameParticipant participant,
            LoLGameParticipant opponent,
            string role,
            Dictionary<string, LoLGameTimelineFrameParticipant>? laneFrameByPuuid,
            double durationMinutes)
        {
            if (laneFrameByPuuid is null
                || !laneFrameByPuuid.TryGetValue(participant.Puuid, out var mine)
                || !laneFrameByPuuid.TryGetValue(opponent.Puuid, out var theirs))
            {
                return null;
            }

            var goldDiff = mine.TotalGold - theirs.TotalGold;
            var xpDiff = mine.Xp - theirs.Xp;
            var csDiff = (mine.MinionsKilled + mine.JungleMinionsKilled) - (theirs.MinionsKilled + theirs.JungleMinionsKilled);

            if (string.Equals(role, "UTILITY", StringComparison.OrdinalIgnoreCase))
            {
                var myVision = ResolveVisionPerMinute(participant, durationMinutes);
                var oppVision = ResolveVisionPerMinute(opponent, durationMinutes);
                var visionDiff = myVision - oppVision;

                return Clamp01(
                    (0.35 * Sigmoid(goldDiff, 0.0, 550.0))
                    + (0.25 * Sigmoid(xpDiff, 0.0, 550.0))
                    + (0.40 * Sigmoid(visionDiff, 0.0, 0.40)));
            }

            if (string.Equals(role, "JUNGLE", StringComparison.OrdinalIgnoreCase))
            {
                return Clamp01(
                    (0.45 * Sigmoid(goldDiff, 0.0, 950.0))
                    + (0.35 * Sigmoid(xpDiff, 0.0, 750.0))
                    + (0.20 * Sigmoid(csDiff, 0.0, 16.0)));
            }

            return Clamp01(
                (0.50 * Sigmoid(goldDiff, 0.0, 950.0))
                + (0.30 * Sigmoid(xpDiff, 0.0, 750.0))
                + (0.20 * Sigmoid(csDiff, 0.0, 18.0)));
        }

        private static double ComputeEconomyPillar(LoLGameParticipantStat stat, RoleProfile profile)
        {
            var gpmScore = Sigmoid(stat.GoldPerMinute, profile.GpmMean, profile.GpmSd);

            if (!profile.UseCsInEconomy)
            {
                return Clamp01(gpmScore);
            }

            var csScore = Sigmoid(stat.CsPerMinute, profile.CsPerMinMean, profile.CsPerMinSd);
            return Clamp01((0.55 * gpmScore) + (0.45 * csScore));
        }

        private static double? ComputeMacroPillar(
            LoLGameParticipant participant,
            double durationMinutes,
            RoleProfile profile,
            ObjectiveEventCounts objectiveEvents,
            bool hasTimelineObjectiveEvents,
            bool hasMatchVision)
        {
            var timeScale = durationMinutes > 0
                ? ReferenceDurationMinutes / Math.Max(durationMinutes, MinDurationFloorMinutes)
                : 1.0;

            var hasObjectiveData = participant.Challenges is not null || hasTimelineObjectiveEvents;
            double? objectiveScore = null;

            if (hasObjectiveData)
            {
                double turretPoints;
                double epicPoints;

                if (participant.Challenges is not null)
                {
                    var c = participant.Challenges;
                    turretPoints = (c.TurretTakedowns + (0.35 * c.TurretPlatesTaken) + (0.50 * c.SoloTurretsLategame)) * timeScale;
                    epicPoints = (c.DragonTakedowns + (1.5 * c.BaronTakedowns) + c.RiftHeraldTakedowns + (0.4 * c.VoidMonsterKill) + (1.5 * c.EpicMonsterSteals)) * timeScale;
                }
                else
                {
                    turretPoints = objectiveEvents.TurretsByPuuid.GetValueOrDefault(participant.Puuid) * timeScale;
                    epicPoints = objectiveEvents.EpicsByPuuid.GetValueOrDefault(participant.Puuid) * timeScale;
                }

                var turretScore = Sigmoid(turretPoints, 2.5, 1.8);
                var epicScore = Sigmoid(epicPoints, 2.5, 1.8);
                objectiveScore = (profile.TurretWeightInObjectives * turretScore) + ((1.0 - profile.TurretWeightInObjectives) * epicScore);
            }

            double? visionScore = null;

            if (profile.IsRiftRole && hasMatchVision)
            {
                var visionPerMin = ResolveVisionPerMinute(participant, durationMinutes);
                visionScore = Sigmoid(visionPerMin, profile.VisionPerMinMean, profile.VisionPerMinSd);
            }

            if (objectiveScore.HasValue && visionScore.HasValue)
            {
                return Clamp01((profile.ObjectiveWeightInMacro * objectiveScore.Value) + ((1.0 - profile.ObjectiveWeightInMacro) * visionScore.Value));
            }

            if (objectiveScore.HasValue)
            {
                return Clamp01(objectiveScore.Value);
            }

            if (visionScore.HasValue)
            {
                return Clamp01(visionScore.Value);
            }

            return null;
        }

        private static double CombinePillars(
            RoleProfile profile,
            double combat,
            double impact,
            double? lane,
            double economy,
            double? macro)
        {
            var weightedSum = (profile.CombatWeight * combat)
                + (profile.ImpactWeight * impact)
                + (profile.EconomyWeight * economy);
            var weightTotal = profile.CombatWeight + profile.ImpactWeight + profile.EconomyWeight;

            if (lane.HasValue && profile.LaneWeight > 0)
            {
                weightedSum += profile.LaneWeight * lane.Value;
                weightTotal += profile.LaneWeight;
            }

            if (macro.HasValue && profile.MacroWeight > 0)
            {
                weightedSum += profile.MacroWeight * macro.Value;
                weightTotal += profile.MacroWeight;
            }

            return weightTotal > 0 ? Clamp01(weightedSum / weightTotal) : 0.0;
        }

        private static Dictionary<string, LoLGameParticipant> BuildLaneOpponentMap(IReadOnlyList<LoLGameParticipant> participants)
        {
            var opponents = new Dictionary<string, LoLGameParticipant>(StringComparer.Ordinal);

            var byRole = participants
                .Where(p => !string.IsNullOrWhiteSpace(p.TeamPosition) && StandardRoles.Contains(p.TeamPosition.Trim()))
                .GroupBy(p => p.TeamPosition.Trim().ToUpperInvariant());

            foreach (var group in byRole)
            {
                var teams = group.GroupBy(p => p.TeamId).ToList();

                // Only pair when exactly one participant per side holds that role (standard 5v5 matchup).
                if (teams.Count == 2 && teams[0].Count() == 1 && teams[1].Count() == 1)
                {
                    var first = teams[0].First();
                    var second = teams[1].First();
                    opponents[first.Puuid] = second;
                    opponents[second.Puuid] = first;
                }
            }

            return opponents;
        }

        private static Dictionary<string, LoLGameTimelineFrameParticipant>? BuildLaneSnapshot(
            IReadOnlyList<LoLGameTimelineFrame> frames,
            int matchDurationSeconds)
        {
            if (frames.Count == 0 || matchDurationSeconds < MinLaneComparisonSeconds)
            {
                return null;
            }

            var targetMs = (int)Math.Min(TargetLaneMinuteMs, matchDurationSeconds * 1000.0 * 0.80);

            var frame = frames
                .Where(f => f.LoLGameTimelineFrameParticipants is { Count: > 0 })
                .MinBy(f => Math.Abs(f.Timestamp - targetMs));

            if (frame is null || Math.Abs(frame.Timestamp - targetMs) > LaneFrameToleranceMs)
            {
                return null;
            }

            return frame.LoLGameTimelineFrameParticipants
                .GroupBy(p => p.ParticipantPUUID)
                .ToDictionary(g => g.Key, g => g.First());
        }

        private static ObjectiveEventCounts CollectObjectiveEvents(IReadOnlyList<LoLGameTimelineEvent> events)
        {
            var turrets = new Dictionary<string, double>(StringComparer.Ordinal);
            var epics = new Dictionary<string, double>(StringComparer.Ordinal);
            var hasAny = false;

            foreach (var evt in events)
            {
                if (evt.EventType == "BUILDING_KILL"
                    && (evt.BuildingType == "TOWER_BUILDING" || evt.BuildingType == "INHIBITOR_BUILDING"))
                {
                    hasAny = true;
                    CreditEventParticipants(turrets, evt, 1.0);
                }
                else if (evt.EventType == "ELITE_MONSTER_KILL")
                {
                    hasAny = true;
                    var weight = evt.MonsterType switch
                    {
                        "BARON_NASHOR" => 1.5,
                        "HORDE" => 0.4,
                        _ => 1.0,
                    };
                    CreditEventParticipants(epics, evt, weight);
                }
            }

            return new ObjectiveEventCounts(turrets, epics, hasAny);
        }

        private static void CreditEventParticipants(Dictionary<string, double> target, LoLGameTimelineEvent evt, double weight)
        {
            var credited = new HashSet<string>(StringComparer.Ordinal);

            if (!string.IsNullOrWhiteSpace(evt.KillerPUUID) && credited.Add(evt.KillerPUUID))
            {
                target[evt.KillerPUUID] = target.GetValueOrDefault(evt.KillerPUUID) + weight;
            }

            if (evt.LoLGameTimelineEventAssists is null)
            {
                return;
            }

            foreach (var assist in evt.LoLGameTimelineEventAssists)
            {
                if (!string.IsNullOrWhiteSpace(assist.ParticipantPUUID) && credited.Add(assist.ParticipantPUUID))
                {
                    target[assist.ParticipantPUUID] = target.GetValueOrDefault(assist.ParticipantPUUID) + weight;
                }
            }
        }

        private static double ResolveVisionPerMinute(LoLGameParticipant participant, double durationMinutes)
        {
            if (participant.Challenges is not null && participant.Challenges.VisionScorePerMinute > 0)
            {
                return participant.Challenges.VisionScorePerMinute;
            }

            return durationMinutes > 0 && participant.VisionScore > 0
                ? participant.VisionScore / durationMinutes
                : 0.0;
        }

        private static double Sigmoid(double value, double mean, double sd)
        {
            if (!double.IsFinite(value) || sd <= 0)
            {
                return 0.5;
            }

            var z = Math.Clamp((value - mean) / sd, -40.0, 40.0);
            return 1.0 / (1.0 + Math.Exp(-z));
        }

        private static double LogSigmoid(double value, double mean, double sd)
        {
            if (!double.IsFinite(value) || value <= 0.0 || mean <= 0.0 || sd <= 0.0)
            {
                return 0.0;
            }

            var z = Math.Clamp(Math.Log(value / mean) / sd, -40.0, 40.0);
            return 1.0 / (1.0 + Math.Exp(-z));
        }

        private static double Clamp01(double value)
            => double.IsFinite(value) ? Math.Min(1.0, Math.Max(0.0, value)) : 0.0;

        private sealed record RoleProfile(
            bool IsRiftRole,
            double KillWeight,
            double AssistWeight,
            double KdaDeathOffset,
            double KdaMean,
            double KpMean,
            double DamageShareMean,
            double DamageShareSd,
            double DpmMean,
            double DpmSd,
            double DamageTakenShareMean,
            double AbsorptionMean,
            double CcPerMinMean,
            double HealShieldPerMinMean,
            double GpmMean,
            double GpmSd,
            double CsPerMinMean,
            double CsPerMinSd,
            bool UseCsInEconomy,
            double VisionPerMinMean,
            double VisionPerMinSd,
            double ObjectiveWeightInMacro,
            double TurretWeightInObjectives,
            double CombatWeight,
            double ImpactWeight,
            double LaneWeight,
            double EconomyWeight,
            double MacroWeight);

        private sealed record TeamTotals(
            int Size,
            int Kills,
            int Deaths,
            int Damage,
            int DamageTaken);

        private sealed record ResolvedTotals(
            int CreepScore,
            int GoldEarned,
            int DamageDealtToChampions,
            int DamageTaken,
            int PhysicalDamageToChampions,
            int MagicDamageToChampions,
            int TrueDamageToChampions,
            int TimeCcOthersSeconds,
            int WardsPlaced,
            int WardsKilled,
            int DurationMs);

        private sealed record ObjectiveEventCounts(
            Dictionary<string, double> TurretsByPuuid,
            Dictionary<string, double> EpicsByPuuid,
            bool HasAny);
    }
}
