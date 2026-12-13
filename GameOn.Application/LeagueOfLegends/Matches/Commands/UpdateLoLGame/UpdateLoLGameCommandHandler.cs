// <copyright file="UpdateLoLGameCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Commands.UpdateLoLGame
{
    using GameOn.Application.LeagueOfLegends.Matches.Commands.RecomputeLoLGameRankChanges;
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using GameOn.External.RiotGames.Interfaces;
    using GameOn.External.RiotGames.Models.DTOs;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// UpdateLoLGameCommandHandler class.
    /// </summary>
    public class UpdateLoLGameCommandHandler : IRequestHandler<UpdateLoLGameCommand, LoLGame>
    {
        private readonly IApplicationDbContext context;
        private readonly IMatchService matchService;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="UpdateLoLGameCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="matchService">Riot Games Match Service, injected.</param>
        /// <param name="mediator">Mediator interface, injected.</param>
        public UpdateLoLGameCommandHandler(IApplicationDbContext context, IMatchService matchService, ISender mediator)
        {
            this.context = context;
            this.matchService = matchService;
            this.mediator = mediator;
        }

        /// <inheritdoc />
        public async Task<LoLGame> Handle(UpdateLoLGameCommand request, CancellationToken cancellationToken)
        {
            var matchInDb = await this.context.LeagueOfLegendsGames.FirstOrDefaultAsync(x => x.MatchId == request.MatchId);

            if (matchInDb is null)
            {
                throw new NotImplementedException("Game doesn't exist in database!");
            }

            // Nulled out now (and persisted at the very next SaveChangesAsync, before old participants
            // are removed below): both columns are Restrict FKs to LoLGameParticipant, so they'd block
            // deletion of the old MVP/ACE participant otherwise.
            matchInDb.MvpParticipantId = null;
            matchInDb.AceParticipantId = null;

            var matchFromRiot = await this.matchService.GetGameById(request.MatchId, cancellationToken);

            if (matchFromRiot is null)
            {
                throw new NotImplementedException("Game doesn't exist in Riot Games API!");
            }

            var timelineFromRiot = await this.matchService.GetGameTimelineById(request.MatchId, cancellationToken);

            if (timelineFromRiot is null)
            {
                throw new NotImplementedException("Timeline doesn't exist in Riot Games API!");
            }

            // The stored game is replaced over several SaveChanges (the order the Restrict FKs below impose): one
            // transaction makes them land together. A failure half-way left the game committed without
            // participants, teams or timeline, and with its GameVersion still set, so no import ever refilled it.
            // Opened after the Riot calls, so that no lock is held during an HTTP request.
            await using var transaction = await this.context.BeginTransactionAsync(cancellationToken);

            // Removing old timeline frames (and, by DB cascade, their events) first and committing
            // before touching participants: LoLGameTimelineEvent has a Restrict FK to LoLGameParticipant,
            // so old participants can't be deleted while old events still reference them.
            var frames = await this.context.LeagueOfLegendsGameTimelineFrames.Where(x => x.MatchId == request.MatchId).ToListAsync(cancellationToken);
            this.context.LeagueOfLegendsGameTimelineFrames.RemoveRange(frames);
            await this.context.SaveChangesAsync(cancellationToken);

            // Updating game participants. Committing the removal on its own, before adding the new
            // participants (with the same MatchId+Puuid alternate key) and the new events that
            // reference them by that same key: EF Core's change tracker otherwise gets confused
            // between the about-to-be-deleted and about-to-be-added participants sharing the same
            // key, and silently clears the events' *PUUID columns instead of persisting them.
            var participants = await this.context.LeagueOfLegendsGameParticipants.Where(x => x.MatchId == request.MatchId).ToListAsync(cancellationToken);
            this.context.LeagueOfLegendsGameParticipants.RemoveRange(participants);

            var oldTeams = await this.context.LeagueOfLegendsGameTeams.Where(x => x.MatchId == request.MatchId).ToListAsync(cancellationToken);
            this.context.LeagueOfLegendsGameTeams.RemoveRange(oldTeams);

            await this.context.SaveChangesAsync(cancellationToken);

            var participantsInDb = new List<LoLGameParticipant>();

            foreach (var participant in matchFromRiot.Info.Participants)
            {
                var participantInDb = new LoLGameParticipant
                {
                    MatchId = request.MatchId,
                    Puuid = participant.Puuid,
                    RiotIdTagLine = participant.RiotIdTagLine,
                    RiotIdGameName = participant.RiotIdGameName,
                    ChampionId = participant.ChampionId,
                    ChampionName = participant.ChampionName,
                    TeamId = participant.TeamId,
                    Win = participant.Win,
                    ChampLevel = participant.ChampLevel,
                    ChampExperience = participant.ChampExperience,
                    ChampionTransform = participant.ChampionTransform,
                    Kills = participant.Kills,
                    Deaths = participant.Deaths,
                    Assists = participant.Assists,
                    AllInPings = participant.AllInPings,
                    AssistMePings = participant.AssistMePings,
                    BaitPings = participant.BaitPings,
                    BasicPings = participant.BasicPings,
                    CommandPings = participant.CommandPings,
                    DangerPings = participant.DangerPings,
                    EnemyMissingPings = participant.EnemyMissingPings,
                    EnemyVisionPings = participant.EnemyVisionPings,
                    HoldPings = participant.HoldPings,
                    NeedVisionPings = participant.NeedVisionPings,
                    OnMyWayPings = participant.OnMyWayPings,
                    PushPings = participant.PushPings,
                    VisionClearedPings = participant.VisionClearedPings,
                    BaronKills = participant.BaronKills,
                    BountyLevel = participant.BountyLevel,
                    ConsumablesPurchased = participant.ConsumablesPurchased,
                    Item0 = participant.Item0,
                    Item1 = participant.Item1,
                    Item2 = participant.Item2,
                    Item3 = participant.Item3,
                    Item4 = participant.Item4,
                    Item5 = participant.Item5,
                    Item6 = participant.Item6,
                    RoleBoundItem = participant.RoleBoundItem,
                    Summoner1Id = participant.Summoner1Id,
                    Summoner2Id = participant.Summoner2Id,
                    TeamPosition = participant.TeamPosition,
                    IndividualPosition = participant.IndividualPosition,
                    VisionScore = participant.VisionScore,
                };

                // Runes are flattened onto the participant: PokeLoL checks the keystone a run imposes.
                var primaryStyle = participant.Perks?.Styles.FirstOrDefault();
                var subStyle = participant.Perks?.Styles.Skip(1).FirstOrDefault();
                if (primaryStyle is not null && primaryStyle.Selections.Count > 0)
                {
                    participantInDb.PerkKeystone = primaryStyle.Selections[0].Perk;
                    participantInDb.PerkPrimaryStyle = primaryStyle.Style;
                    participantInDb.PerkSubStyle = subStyle?.Style;
                    participantInDb.PerkIds = string.Join(",", participant.Perks!.Styles.SelectMany(x => x.Selections).Select(x => x.Perk).Where(x => x > 0));
                    var shards = participant.Perks.StatPerks;
                    participantInDb.StatPerkIds = shards is null ? null : string.Join(",", new[] { shards.Offense, shards.Flex, shards.Defense }.Where(x => x > 0));
                }

                if (participant.RiotChallenges is not null)
                {
                    participantInDb.Challenges = MapChallenges(participant.RiotChallenges);
                }

                // Checking if participant is a GameOn! User
                var playerInDb = await this.context.Players.FirstOrDefaultAsync(x => x.RiotGamesPUUID == participant.Puuid);
                if (playerInDb is not null)
                {
                    participantInDb.PlayerId = playerInDb.Id;
                }

                this.context.LeagueOfLegendsGameParticipants.Add(participantInDb);
                participantsInDb.Add(participantInDb);
            }

            var framesInDb = new List<LoLGameTimelineFrame>();

            // Updating timeline
            foreach (var frame in timelineFromRiot.Info.Frames)
            {
                // Inserting / updating frame
                var frameInDb = new LoLGameTimelineFrame
                {
                    MatchId = request.MatchId,
                    Timestamp = frame.Timestamp,
                    LoLGameTimelineFrameParticipants = new List<LoLGameTimelineFrameParticipant>(),
                };

                if (frame.ParticipantFrames is not null)
                {
                    foreach (var prop in frame.ParticipantFrames.GetType().GetProperties())
                    {
                        var participant = prop.GetValue(frame.ParticipantFrames, null) as ParticipantFrameDto;
    #pragma warning disable CS8602 // Dereference of a possibly null reference.
                        var puuid = timelineFromRiot.Info.Participants.First(x => x.ParticipantId == participant.ParticipantId).PUUID;
                        frameInDb.LoLGameTimelineFrameParticipants.Add(new LoLGameTimelineFrameParticipant
                        {
                            CurrentGold = participant.CurrentGold,
                            GoldPerSecond = participant.GoldPerSecond,
                            JungleMinionsKilled = participant.JungleMinionsKilled,
                            Level = participant.Level,
                            MinionsKilled = participant.MinionsKilled,
                            ParticipantId = participant.ParticipantId,
                            ParticipantPUUID = puuid,
                            PositionX = participant.Position?.X ?? 0,
                            PositionY = participant.Position?.Y ?? 0,
                            TimeEnemySpentControlled = participant.TimeEnemySpentControlled,
                            TotalGold = participant.TotalGold,
                            Xp = participant.Xp,
                            MagicDamageDone = participant.DamageStats.MagicDamageDone,
                            MagicDamageDoneToChampions = participant.DamageStats.MagicDamageDoneToChampions,
                            MagicDamageTaken = participant.DamageStats.MagicDamageTaken,
                            PhysicalDamageDone = participant.DamageStats.PhysicalDamageDone,
                            PhysicalDamageDoneToChampions = participant.DamageStats.PhysicalDamageDoneToChampions,
                            TotalDamageDone = participant.DamageStats.TotalDamageDone,
                            TotalDamageDoneToChampions = participant.DamageStats.TotalDamageDoneToChampions,
                            TotalDamageTaken = participant.DamageStats.TotalDamageTaken,
                            TrueDamageDone = participant.DamageStats.TrueDamageDone,
                            TrueDamageTaken = participant.DamageStats.TrueDamageTaken,
                            TrueDamageDoneToChampions = participant.DamageStats.TrueDamageDoneToChampions,
                            PhysicalDamageTaken = participant.DamageStats.PhysicalDamageTaken,
                            AbilityHaste = participant.ChampionStats.AbilityHaste,
                            AbilityPower = participant.ChampionStats.AbilityPower,
                            Armor = participant.ChampionStats.Armor,
                            ArmorPen = participant.ChampionStats.ArmorPen,
                            ArmorPenPercent = participant.ChampionStats.ArmorPenPercent,
                            AttackDamage = participant.ChampionStats.AttackDamage,
                            AttackSpeed = participant.ChampionStats.AttackSpeed,
                            BonusArmorPenPercent = participant.ChampionStats.BonusArmorPenPercent,
                            BonusMagicPenPercent = participant.ChampionStats.BonusMagicPenPercent,
                            CcReduction = participant.ChampionStats.CcReduction,
                            CooldownReduction = participant.ChampionStats.CooldownReduction,
                            Health = participant.ChampionStats.Health,
                            HealthMax = participant.ChampionStats.HealthMax,
                            HealthRegen = participant.ChampionStats.HealthRegen,
                            Lifesteal = participant.ChampionStats.Lifesteal,
                            MagicPen = participant.ChampionStats.MagicPen,
                            MagicPenPercent = participant.ChampionStats.MagicPenPercent,
                            MagicResist = participant.ChampionStats.MagicResist,
                            MovementSpeed = participant.ChampionStats.MovementSpeed,
                            Omnivamp = participant.ChampionStats.Omnivamp,
                            PhysicalVamp = participant.ChampionStats.PhysicalVamp,
                            Power = participant.ChampionStats.Power,
                            PowerMax = participant.ChampionStats.PowerMax,
                            PowerRegen = participant.ChampionStats.PowerRegen,
                            SpellVamp = participant.ChampionStats.SpellVamp,
                        });
    #pragma warning restore CS8602 // Dereference of a possibly null reference.
                    }
                }

                frameInDb.LoLGameTimelineEvents = frame.Events
                    .Select(evt => MapEvent(request.MatchId, evt, timelineFromRiot.Info.Participants))
                    .ToList();

                this.context.LeagueOfLegendsGameTimelineFrames.Add(frameInDb);
                framesInDb.Add(frameInDb);
            }

            // Flushing now assigns participantsInDb[*].Id (identity columns, still 0 on the new,
            // not-yet-saved entities): DetermineMvpAndAce below needs the real values to set
            // matchInDb.MvpParticipantId/AceParticipantId (plain int FKs, no navigation-based fixup).
            await this.context.SaveChangesAsync(cancellationToken);

            ComputeParticipantStats(participantsInDb, framesInDb);

            // Updating game
            matchInDb.GameId = matchFromRiot.Info.GameId;
            matchInDb.EndOfGameResult = matchFromRiot.Info.EndOfGameResult;
            matchInDb.GameVersion = matchFromRiot.Info.GameVersion;
            matchInDb.FrameInterval = timelineFromRiot.Info.FrameInterval;

            // Riot timestamps are epoch milliseconds, and dates are persisted in UTC: converting to the
            // server clock here would make the stored value depend on where the API happens to run.
            matchInDb.GameStart = DateTime.UnixEpoch.AddMilliseconds(matchFromRiot.Info.GameStartTimeStamp);
            matchInDb.GameEnd = DateTime.UnixEpoch.AddMilliseconds((double)matchFromRiot.Info.GameEndTimestamp);

            var queueExists = await this.context.LeagueOfLegendsQueues.AnyAsync(x => x.Id == matchFromRiot.Info.QueueId, cancellationToken);
            matchInDb.QueueId = queueExists ? matchFromRiot.Info.QueueId : null;

            matchInDb.IsRemake = matchFromRiot.Info.Participants.All(x => x.GameEndedInEarlySurrender);

            if (matchInDb.IsRemake)
            {
                matchInDb.WinningTeamId = null;
            }
            else
            {
                foreach (var team in matchFromRiot.Info.Teams)
                {
                    if (team.HasWon)
                    {
                        matchInDb.WinningTeamId = team.TeamId;
                    }
                }
            }

            foreach (var team in matchFromRiot.Info.Teams)
            {
                this.context.LeagueOfLegendsGameTeams.Add(MapTeam(request.MatchId, team));
            }

            var (mvpParticipantId, aceParticipantId) = LoLGameParticipantStatCalculator.DetermineMvpAndAce(
                participantsInDb,
                matchInDb.WinningTeamId,
                matchInDb.IsRemake);
            matchInDb.MvpParticipantId = mvpParticipantId;
            matchInDb.AceParticipantId = aceParticipantId;

            await this.context.SaveChangesAsync(cancellationToken);

            // Committed before the LP recompute below, which keeps the transaction short: the recompute is
            // idempotent, and every refresh runs it again over the last week.
            await transaction.CommitAsync(cancellationToken);

            // Participants were just deleted and recreated, and their LP changes went with them (cascade).
            // Put back from the snapshots, which a game import never touches. Bounded to this game's own
            // window: a backfill re-importing years of games must not recompute years of history each time.
            if (matchInDb.QueueId is not null && LoLGameRankChangeCalculator.RankedQueueTypes.ContainsKey(matchInDb.QueueId.Value))
            {
                foreach (var playerId in participantsInDb.Where(x => x.PlayerId is not null).Select(x => x.PlayerId!.Value).Distinct())
                {
                    await this.mediator.Send(
                        new RecomputeLoLGameRankChangesCommand { PlayerId = playerId, Since = matchInDb.GameEnd, Until = matchInDb.GameEnd },
                        cancellationToken);
                }
            }

            return matchInDb;
        }

        private static void ComputeParticipantStats(List<LoLGameParticipant> participants, List<LoLGameTimelineFrame> frames)
        {
            var lastFrameTimestampMs = frames.Count > 0 ? frames.Max(f => f.Timestamp) : 0;

            var lastFrameParticipants = frames
                .Where(f => f.Timestamp == lastFrameTimestampMs)
                .SelectMany(f => f.LoLGameTimelineFrameParticipants)
                .GroupBy(p => p.ParticipantPUUID)
                .ToDictionary(g => g.Key, g => g.First());

            var events = frames.SelectMany(f => f.LoLGameTimelineEvents).ToList();

            var wardsPlacedByPuuid = events
                .Where(e => e.EventType == "WARD_PLACED" && e.CreatorPUUID is not null)
                .GroupBy(e => e.CreatorPUUID!)
                .ToDictionary(g => g.Key, g => g.Count());

            var wardsKilledByPuuid = events
                .Where(e => e.EventType == "WARD_KILL" && e.KillerPUUID is not null)
                .GroupBy(e => e.KillerPUUID!)
                .ToDictionary(g => g.Key, g => g.Count());

            foreach (var teamParticipants in participants.GroupBy(p => p.TeamId))
            {
                var teamKills = teamParticipants.Sum(p => p.Kills);
                var teamDamage = teamParticipants.Sum(p =>
                    lastFrameParticipants.TryGetValue(p.Puuid, out var frame) ? frame.TotalDamageDoneToChampions : 0);

                foreach (var participant in teamParticipants)
                {
                    lastFrameParticipants.TryGetValue(participant.Puuid, out var lastFrame);

                    participant.Stats = LoLGameParticipantStatCalculator.Compute(
                        participant,
                        teamKills,
                        teamDamage,
                        lastFrame,
                        lastFrameTimestampMs,
                        wardsPlacedByPuuid.GetValueOrDefault(participant.Puuid),
                        wardsKilledByPuuid.GetValueOrDefault(participant.Puuid),
                        participant.Stats);
                }
            }
        }

        private static LoLGameTeam MapTeam(string matchId, TeamDto dto)
        {
            return new LoLGameTeam
            {
                MatchId = matchId,
                TeamId = dto.TeamId,
                Win = dto.HasWon,
                ChampionKills = dto.Objectives.Champion.Kills,
                TowerKills = dto.Objectives.Tower.Kills,
                InhibitorKills = dto.Objectives.Inhibitor.Kills,
                DragonKills = dto.Objectives.Dragon.Kills,
                RiftHeraldKills = dto.Objectives.RiftHerald.Kills,
                BaronKills = dto.Objectives.Baron.Kills,
                HordeKills = dto.Objectives.Horde.Kills,
                FirstBlood = dto.Objectives.Champion.First,
                FirstTower = dto.Objectives.Tower.First,
                FirstInhibitor = dto.Objectives.Inhibitor.First,
                FirstDragon = dto.Objectives.Dragon.First,
                FirstBaron = dto.Objectives.Baron.First,
                FirstRiftHerald = dto.Objectives.RiftHerald.First,
                FirstHorde = dto.Objectives.Horde.First,
            };
        }

        private static LoLGameParticipantChallenge MapChallenges(ChallengesDto dto)
        {
            return new LoLGameParticipantChallenge
            {
                OneTwoAssistStreakCount = dto.OneTwoAssistStreakCount,
                BaronBuffGoldAdvantageOverThreshold = dto.BaronBuffGoldAdvantageOverThreshold,
                ControlWardTimeCoverageInRiverOrEnemyHalf = dto.ControlWardTimeCoverageInRiverOrEnemyHalf,
                EarliestBaron = dto.EarliestBaron,
                EarliestDragonTakedown = dto.EarliestDragonTakedown,
                EarliestElderDragon = dto.EarliestElderDragon,
                EarlyLaningPhaseGoldExpAdvantage = dto.EarlyLaningPhaseGoldExpAdvantage,
                FasterSupportQuestCompletion = dto.FasterSupportQuestCompletion,
                FastestLegendary = dto.FastestLegendary,
                HadAfkTeammate = dto.HadAfkTeammate,
                HighestChampionDamage = dto.HighestChampionDamage,
                HighestCrowdControlScore = dto.HighestCrowdControlScore,
                HighestWardKills = dto.HighestWardKills,
                JunglerKillsEarlyJungle = dto.JunglerKillsEarlyJungle,
                KillsOnLanersEarlyJungleAsJungler = dto.KillsOnLanersEarlyJungleAsJungler,
                LaningPhaseGoldExpAdvantage = dto.LaningPhaseGoldExpAdvantage,
                LegendaryCount = dto.LegendaryCount,
                MaxCsAdvantageOnLaneOpponent = dto.MaxCsAdvantageOnLaneOpponent,
                MaxLevelLeadLaneOpponent = dto.MaxLevelLeadLaneOpponent,
                MostWardsDestroyedOneSweeper = dto.MostWardsDestroyedOneSweeper,
                MythicItemUsed = dto.MythicItemUsed,
                PlayedChampSelectPosition = dto.PlayedChampSelectPosition,
                SoloTurretsLategame = dto.SoloTurretsLategame,
                TakedownsFirst25Minutes = dto.TakedownsFirst25Minutes,
                TeleportTakedowns = dto.TeleportTakedowns,
                ThirdInhibitorDestroyedTime = dto.ThirdInhibitorDestroyedTime,
                ThreeWardsOneSweeperCount = dto.ThreeWardsOneSweeperCount,
                VisionScoreAdvantageLaneOpponent = dto.VisionScoreAdvantageLaneOpponent,
                InfernalScalePickup = dto.InfernalScalePickup,
                FistBumpParticipation = dto.FistBumpParticipation,
                VoidMonsterKill = dto.VoidMonsterKill,
                AbilityUses = dto.AbilityUses,
                AcesBefore15Minutes = dto.AcesBefore15Minutes,
                AlliedJungleMonsterKills = dto.AlliedJungleMonsterKills,
                BaronTakedowns = dto.BaronTakedowns,
                BlastConeOppositeOpponentCount = dto.BlastConeOppositeOpponentCount,
                BountyGold = dto.BountyGold,
                BuffsStolen = dto.BuffsStolen,
                CompleteSupportQuestInTime = dto.CompleteSupportQuestInTime,
                ControlWardsPlaced = dto.ControlWardsPlaced,
                DamagePerMinute = dto.DamagePerMinute,
                DamageTakenOnTeamPercentage = dto.DamageTakenOnTeamPercentage,
                DancedWithRiftHerald = dto.DancedWithRiftHerald,
                DeathsByEnemyChamps = dto.DeathsByEnemyChamps,
                DodgeSkillShotsSmallWindow = dto.DodgeSkillShotsSmallWindow,
                DoubleAces = dto.DoubleAces,
                DragonTakedowns = dto.DragonTakedowns,
                EffectiveHealAndShielding = dto.EffectiveHealAndShielding,
                ElderDragonKillsWithOpposingSoul = dto.ElderDragonKillsWithOpposingSoul,
                ElderDragonMultikills = dto.ElderDragonMultikills,
                EnemyChampionImmobilizations = dto.EnemyChampionImmobilizations,
                EnemyJungleMonsterKills = dto.EnemyJungleMonsterKills,
                EpicMonsterKillsNearEnemyJungler = dto.EpicMonsterKillsNearEnemyJungler,
                EpicMonsterKillsWithin30SecondsOfSpawn = dto.EpicMonsterKillsWithin30SecondsOfSpawn,
                EpicMonsterSteals = dto.EpicMonsterSteals,
                EpicMonsterStolenWithoutSmite = dto.EpicMonsterStolenWithoutSmite,
                FlawlessAces = dto.FlawlessAces,
                FullTeamTakedown = dto.FullTeamTakedown,
                GameLength = dto.GameLength,
                GoldPerMinute = dto.GoldPerMinute,
                HadOpenNexus = dto.HadOpenNexus,
                ImmobilizeAndKillWithAlly = dto.ImmobilizeAndKillWithAlly,
                JungleCsBefore10Minutes = dto.JungleCsBefore10Minutes,
                JunglerTakedownsNearDamagedEpicMonster = dto.JunglerTakedownsNearDamagedEpicMonster,
                Kda = dto.Kda,
                KillAfterHiddenWithAlly = dto.KillAfterHiddenWithAlly,
                KillParticipation = dto.KillParticipation,
                KillsNearEnemyTurret = dto.KillsNearEnemyTurret,
                KillsOnOtherLanesEarlyJungleAsLaner = dto.KillsOnOtherLanesEarlyJungleAsLaner,
                KillsUnderOwnTurret = dto.KillsUnderOwnTurret,
                KillsWithHelpFromEpicMonster = dto.KillsWithHelpFromEpicMonster,
                KnockEnemyIntoTeamAndKill = dto.KnockEnemyIntoTeamAndKill,
                KTurretsDestroyedBeforePlatesFall = dto.KTurretsDestroyedBeforePlatesFall,
                LandSkillShotsEarlyGame = dto.LandSkillShotsEarlyGame,
                LaneMinionsFirst10Minutes = dto.LaneMinionsFirst10Minutes,
                LostAnInhibitor = dto.LostAnInhibitor,
                MaxKillDeficit = dto.MaxKillDeficit,
                MejaisFullStackInTime = dto.MejaisFullStackInTime,
                MoreEnemyJungleThanOpponent = dto.MoreEnemyJungleThanOpponent,
                MultiKillOneSpell = dto.MultiKillOneSpell,
                Multikills = dto.Multikills,
                MultikillsAfterAggressiveFlash = dto.MultikillsAfterAggressiveFlash,
                MultiTurretRiftHeraldCount = dto.MultiTurretRiftHeraldCount,
                OuterTurretExecutesBefore10Minutes = dto.OuterTurretExecutesBefore10Minutes,
                OutnumberedKills = dto.OutnumberedKills,
                OutnumberedNexusKill = dto.OutnumberedNexusKill,
                PerfectDragonSoulsTaken = dto.PerfectDragonSoulsTaken,
                PerfectGame = dto.PerfectGame,
                PickKillWithAlly = dto.PickKillWithAlly,
                PoroExplosions = dto.PoroExplosions,
                QuickCleanse = dto.QuickCleanse,
                QuickFirstTurret = dto.QuickFirstTurret,
                RiftHeraldTakedowns = dto.RiftHeraldTakedowns,
                SaveAllyFromDeath = dto.SaveAllyFromDeath,
                ScuttleCrabKills = dto.ScuttleCrabKills,
                SkillshotsDodged = dto.SkillshotsDodged,
                SkillshotsHit = dto.SkillshotsHit,
                SnowballsHit = dto.SnowballsHit,
                SoloBaronKills = dto.SoloBaronKills,
                SoloKills = dto.SoloKills,
                StealthWardsPlaced = dto.StealthWardsPlaced,
                SurvivedSingleDigitHpCount = dto.SurvivedSingleDigitHpCount,
                SurvivedThreeImmobilizesInFight = dto.SurvivedThreeImmobilizesInFight,
                TakedownOnFirstTurret = dto.TakedownOnFirstTurret,
                Takedowns = dto.Takedowns,
                TakedownsAfterGainingLevelAdvantage = dto.TakedownsAfterGainingLevelAdvantage,
                TakedownsBeforeJungleMinionSpawn = dto.TakedownsBeforeJungleMinionSpawn,
                TakedownsInEnemyFountain = dto.TakedownsInEnemyFountain,
                TeamBaronKills = dto.TeamBaronKills,
                TeamDamagePercentage = dto.TeamDamagePercentage,
                TeamElderDragonKills = dto.TeamElderDragonKills,
                TeamRiftHeraldKills = dto.TeamRiftHeraldKills,
                TookLargeDamageSurvived = dto.TookLargeDamageSurvived,
                TurretPlatesTaken = dto.TurretPlatesTaken,
                TurretsTakenWithRiftHerald = dto.TurretsTakenWithRiftHerald,
                TurretTakedowns = dto.TurretTakedowns,
                TwentyMinionsIn3SecondsCount = dto.TwentyMinionsIn3SecondsCount,
                UnseenRecalls = dto.UnseenRecalls,
                VisionScorePerMinute = dto.VisionScorePerMinute,
                WardsGuarded = dto.WardsGuarded,
                WardTakedowns = dto.WardTakedowns,
                WardTakedownsBefore20M = dto.WardTakedownsBefore20M,
            };
        }

        private static LoLGameTimelineEvent MapEvent(string matchId, EventDto evt, List<ParticipantTimeLineDto> participants)
        {
            string? ResolvePuuid(int? participantId)
                => participantId is null ? null : participants.FirstOrDefault(x => x.ParticipantId == participantId)?.PUUID;

            return new LoLGameTimelineEvent
            {
                MatchId = matchId,
                Timestamp = evt.Timestamp,
                RealTimestamp = evt.RealTimestamp,
                EventType = evt.Type,
                ParticipantId = evt.ParticipantId,
                ParticipantPUUID = ResolvePuuid(evt.ParticipantId),
                KillerId = evt.KillerId,
                KillerPUUID = ResolvePuuid(evt.KillerId),
                VictimId = evt.VictimId,
                VictimPUUID = ResolvePuuid(evt.VictimId),
                KillerTeamId = evt.KillerTeamId,
                TeamId = evt.TeamId,
                Bounty = evt.Bounty,
                ShutdownBounty = evt.ShutdownBounty,
                KillStreakLength = evt.KillStreakLength,
                MultiKillLength = evt.MultiKillLength,
                KillType = evt.KillType,
                ItemId = evt.ItemId,
                BeforeId = evt.BeforeId,
                AfterId = evt.AfterId,
                GoldGain = evt.GoldGain,
                SkillSlot = evt.SkillSlot,
                LevelUpType = evt.LevelUpType,
                Level = evt.Level,
                WardType = evt.WardType,
                CreatorId = evt.CreatorId,
                CreatorPUUID = ResolvePuuid(evt.CreatorId),
                BuildingType = evt.BuildingType,
                TowerType = evt.TowerType,
                LaneType = evt.LaneType,
                MonsterType = evt.MonsterType,
                MonsterSubType = evt.MonsterSubType,
                TransformType = evt.TransformType,
                DragonSoulType = evt.DragonSoulType,
                PositionX = evt.Position?.X,
                PositionY = evt.Position?.Y,
                LoLGameTimelineEventAssists = evt.AssistingParticipantIds?
                    .Select(participantId => new LoLGameTimelineEventAssist
                    {
                        MatchId = matchId,
                        ParticipantId = participantId,
                        ParticipantPUUID = ResolvePuuid(participantId),
                    })
                    .ToList() ?? new List<LoLGameTimelineEventAssist>(),
            };
        }
    }
}
