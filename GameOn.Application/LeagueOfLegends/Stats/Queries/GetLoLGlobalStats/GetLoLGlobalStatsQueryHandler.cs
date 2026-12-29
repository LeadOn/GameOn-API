// <copyright file="GetLoLGlobalStatsQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Stats.Queries.GetLoLGlobalStats
{
    using System.Globalization;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetLoLGlobalStatsQueryHandler class.
    /// </summary>
    public class GetLoLGlobalStatsQueryHandler : IRequestHandler<GetLoLGlobalStatsQuery, LoLGlobalStatsDto>
    {
        private const int FifteenMinutesInMs = 900_000;
        private const int TwentyMinutesInMs = 1_200_000;
        private const int MinimumGamesForOneTrick = 10;
        private const int MinimumGamesForCursedPatch = 10;
        private const int ComebackGoldDeficit = 1000;
        private const int MinimumJungleMonstersForThief = 20;

        // Any player actually playing reaches this level well before the 15 minutes mark, however passive.
        // Below it, the player was AFK and would win the Pacifist award by default.
        private const int MinimumLevelForPacifist = 8;

        // Matched against LoLQueue.Map + Description to keep only games against real opponents. The
        // referential is bilingual: Riot's own queues.json is in English, while the entries missing
        // from it are completed from Community Dragon in French (see SyncQueuesCommandHandler), which
        // is where the custom game queues (3100 blind, 3110 draft, 3140 practice tool) come from --
        // hence "personnalis", which covers "partie personnalisée" and "personnalisé".
        private static readonly string[] ExcludedQueueTypeKeywords = { "Co-op", "Bot", "Tutorial", "Custom", "personnalis", "entraînement" };

        // LoLGame.GameStart is stored in the API server clock, and the production container runs in UTC
        // (no TZ set in the Dockerfile), so stored values are UTC. Awards that reason about the hour of
        // the day (Night Owl) need the players' wall clock instead, hence this explicit conversion.
        private static readonly TimeZoneInfo PlayersTimeZone =
            TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Paris", out var timeZone) ? timeZone : TimeZoneInfo.Utc;

        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetLoLGlobalStatsQueryHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public GetLoLGlobalStatsQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc />
        public async Task<LoLGlobalStatsDto> Handle(GetLoLGlobalStatsQuery request, CancellationToken cancellationToken)
        {
            // Match-v5 and league-v4 don't use the same queue identifiers.
            var matchQueueId = request.Queue switch
            {
                LoLQueueFilter.Solo => 420,
                LoLQueueFilter.Flex => 440,
                _ => (int?)null,
            };

            var rankQueueType = request.Queue switch
            {
                LoLQueueFilter.Solo => "RANKED_SOLO_5x5",
                LoLQueueFilter.Flex => "RANKED_FLEX_SR",
                _ => null,
            };

            // GameStart is stored in UTC (see PlayersTimeZone), so the cutoff uses the same clock.
            DateTime? since = request.Period switch
            {
                LoLStatsPeriod.Week => DateTime.UtcNow.AddDays(-7),
                LoLStatsPeriod.Month => DateTime.UtcNow.AddMonths(-1),
                LoLStatsPeriod.ThreeMonths => DateTime.UtcNow.AddMonths(-3),
                LoLStatsPeriod.SixMonths => DateTime.UtcNow.AddMonths(-6),
                _ => null,
            };

            // Games whose queue could not be resolved are dropped entirely: without a LoLQueue row there
            // is no way to tell a real game from a bot or custom one, and they would slip past the
            // keyword exclusion below (empty Map + Description matches no keyword).
            var participantsQuery = this.context.LeagueOfLegendsGameParticipants
                .Where(x => x.PlayerId != null && x.ChampionName != string.Empty && x.Game.Queue != null);

            // Crew participations only, unless the caller asks otherwise: an account outside the crew is
            // one whose numbers we deliberately stopped counting, so it never wins an award and never
            // weighs on a champion's win rate. Its games stay in the database and on its own profile,
            // they just leave this dataset.
            if (!request.IncludeOutOfCrew)
            {
                participantsQuery = participantsQuery.Where(x => x.Player.InCrew);
            }

            if (matchQueueId is not null)
            {
                participantsQuery = participantsQuery.Where(x => x.Game.QueueId == matchQueueId);
            }
            else if (request.RankedOnly)
            {
                participantsQuery = participantsQuery.Where(x => x.Game.QueueId == 420 || x.Game.QueueId == 440);
            }

            if (since is not null)
            {
                participantsQuery = participantsQuery.Where(x => x.Game.GameStart >= since);
            }

            // Smurfs are accounts like any other here: they hold their own games and win awards in their
            // own name, since a record is about a game played, not about the person who played it.
            // IncludeSmurfs = false answers the other reading -- one record per member -- by dropping the
            // secondary accounts entirely rather than merging them into their owner, which would mix two
            // ladders and two champion pools into one meaningless card.
            if (!request.IncludeSmurfs)
            {
                participantsQuery = participantsQuery.Where(x => x.Player.PrimaryPlayerId == null);
            }

            // Every game participation linked to a GameOn player, with its game context.
            // Rows with an empty champion name are placeholders left by failed imports and are excluded,
            // as are remakes (LoLGame.IsRemake) and games without real opponents (bots, customs, tutorials).
            // Every account stands on its own here, smurfs included: a smurf is a separate account with
            // its own games and its own records, and Player.PrimaryPlayerId only says who it belongs to.
            var participants = (await participantsQuery
                .Select(x => new
                {
                    PlayerId = x.PlayerId!.Value,
                    x.MatchId,
                    x.Puuid,
                    x.ChampionName,
                    x.Kills,
                    x.Deaths,
                    x.Assists,
                    Pings = x.AllInPings + x.AssistMePings + x.BaitPings + x.BasicPings + x.CommandPings
                        + x.DangerPings + x.EnemyMissingPings + x.EnemyVisionPings + x.HoldPings
                        + x.NeedVisionPings + x.OnMyWayPings + x.PushPings + x.VisionClearedPings,
                    x.ConsumablesPurchased,
                    x.Win,
                    x.TeamId,
                    Kda = x.Stats != null ? x.Stats.Kda : (double?)null,
                    x.Game.GameStart,
                    x.Game.GameVersion,
                    QueueMap = x.Game.Queue != null ? x.Game.Queue.Map : null,
                    QueueDescription = x.Game.Queue != null ? x.Game.Queue.Description : null,
                    x.Game.IsRemake,
                })
                .ToListAsync(cancellationToken))
                .Where(x => !x.IsRemake
                    && !ExcludedQueueTypeKeywords.Any(keyword =>
                        ((x.QueueMap ?? string.Empty) + " " + (x.QueueDescription ?? string.Empty))
                            .Contains(keyword, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var topChampions = participants
                .GroupBy(x => x.ChampionName)
                .Select(g => new
                {
                    Stat = new LoLCrewChampionStatDto
                    {
                        ChampionName = g.Key,
                        GamesPlayed = g.Count(),
                        Wins = g.Count(x => x.Win),
                        WinRate = Math.Round(100.0 * g.Count(x => x.Win) / g.Count(), 1),
                        Kda = Math.Round(g.Select(x => x.Kda).Where(x => x is not null).Select(x => x!.Value).DefaultIfEmpty(0).Average(), 2),
                    },

                    // Who played it the most, within the very same games. Per account like every award:
                    // with smurfs included, a main and its smurf compete separately. Ties go to the one who
                    // won more on it, then to the lowest ID, so that the pick doesn't flip between refreshes.
                    TopPlayer = g
                        .GroupBy(x => x.PlayerId)
                        .Select(p => new { PlayerId = p.Key, GamesPlayed = p.Count(), Wins = p.Count(x => x.Win) })
                        .OrderByDescending(p => p.GamesPlayed)
                        .ThenByDescending(p => p.Wins)
                        .ThenBy(p => p.PlayerId)
                        .First(),
                })
                .OrderByDescending(x => x.Stat.GamesPlayed)
                .ThenByDescending(x => x.Stat.WinRate)
                .ThenBy(x => x.Stat.ChampionName, StringComparer.Ordinal)
                .Take(5)
                .ToList();

            var topChampionPlayerIds = topChampions.Select(x => x.TopPlayer.PlayerId).Distinct().ToList();
            var topChampionPlayers = await this.context.Players
                .Where(x => topChampionPlayerIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, cancellationToken);

            foreach (var topChampion in topChampions)
            {
                topChampion.Stat.TopPlayer = new LoLChampionTopPlayerDto
                {
                    Player = new PlayerDto(topChampionPlayers[topChampion.TopPlayer.PlayerId]),
                    GamesPlayed = topChampion.TopPlayer.GamesPlayed,
                };
            }

            var result = new LoLGlobalStatsDto
            {
                TotalGamesAnalyzed = participants.Select(x => x.MatchId).Distinct().Count(),
                TotalPlayersTracked = participants.Select(x => x.PlayerId).Distinct().Count(),
                TopChampions = topChampions.Select(x => x.Stat).ToList(),
            };

            if (participants.Count == 0)
            {
                return result;
            }

            // Bot/co-op games are excluded from participants above, but their timeline frames are still
            // in the database with several bots sharing the same placeholder PUUID ("BOT"). Restricting
            // the frame queries below to tracked matches avoids duplicate (MatchId, ParticipantPUUID) keys.
            var trackedMatchIds = participants.Select(x => x.MatchId).Distinct().ToList();

            // Rank history snapshots, used for the LP drop award. Snapshots are ranked by nature,
            // so the RankedOnly flag doesn't apply here. Restricted to the crew like the participations
            // above, and by the same flag: the awards describe the crew, not every account the database
            // happens to hold.
            var rankHistoryQuery = this.context.LeagueOfLegendsRankHistory.AsQueryable();

            if (!request.IncludeOutOfCrew)
            {
                rankHistoryQuery = rankHistoryQuery.Where(x => x.Player.InCrew);
            }

            if (rankQueueType is not null)
            {
                rankHistoryQuery = rankHistoryQuery.Where(x => x.QueueType == rankQueueType);
            }

            if (since is not null)
            {
                rankHistoryQuery = rankHistoryQuery.Where(x => x.CreatedOn >= since);
            }

            // Same reading as the participations above: without smurfs, the LP drop award is about the
            // members' own ladders only. Left out of sync, a smurf could win it while its games were
            // already excluded from every other award.
            if (!request.IncludeSmurfs)
            {
                rankHistoryQuery = rankHistoryQuery.Where(x => x.Player.PrimaryPlayerId == null);
            }

            var rankHistory = await rankHistoryQuery
                .Select(x => new { x.PlayerId, x.QueueType, x.Tier, x.Rank, x.LeaguePoints, x.Wins, x.Losses, x.CreatedOn, x.SeasonId })
                .ToListAsync(cancellationToken);

            var seasons = await this.context.LeagueOfLegendsSeasons
                .AsNoTracking()
                .ToListAsync(cancellationToken);
            var seasonById = seasons.ToDictionary(x => x.Id);

            // Timeline frames of the tracked games, reduced to the three frames the awards need: the last
            // one of each game, the one right before it, and the first one at or after the 20 minutes mark.
            // Picking them with correlated MAX/MIN subqueries over the frame table made SQL Server rescan
            // that table for every row of the (ten times larger) frame participant table, which times out
            // on the whole history. Frames are cheap to list on their own, so the three targets are
            // resolved here and their participant rows fetched by foreign key afterwards.
            var frames = await this.context.LeagueOfLegendsGameTimelineFrames
                .Where(x => trackedMatchIds.Contains(x.MatchId))
                .Select(x => new { x.Id, x.MatchId, x.Timestamp })
                .ToListAsync(cancellationToken);

            var lastFrameIds = new HashSet<int>();
            var previousFrameIds = new HashSet<int>();
            var frameAt20Ids = new HashSet<int>();

            foreach (var game in frames.GroupBy(x => x.MatchId))
            {
                var ordered = game.OrderBy(x => x.Timestamp).ToList();

                lastFrameIds.Add(ordered[^1].Id);

                // Second to last frame, for the squirrel award: between it and the final frame, current
                // gold can only grow faster than total gold earned if the player sold items.
                if (ordered.Count > 1)
                {
                    previousFrameIds.Add(ordered[^2].Id);
                }

                // First frame at or after the 20 minutes mark, for the comeback award.
                var frameAt20 = ordered.FirstOrDefault(x => x.Timestamp >= TwentyMinutesInMs);

                if (frameAt20 is not null)
                {
                    frameAt20Ids.Add(frameAt20.Id);
                }
            }

            var neededFrameIds = lastFrameIds.Concat(previousFrameIds).Concat(frameAt20Ids).Distinct().ToList();
            var frameById = frames.ToDictionary(x => x.Id);

            var frameParticipants = await this.context.LeagueOfLegendsGameTimelineFrameParticipants
                .Where(x => neededFrameIds.Contains(x.LoLGameTimelineFrameId))
                .Select(x => new
                {
                    x.LoLGameTimelineFrameId,
                    x.ParticipantId,
                    x.ParticipantPUUID,
                    x.Level,
                    x.CurrentGold,
                    x.TotalGold,
                    x.TotalDamageTaken,
                    x.TotalDamageDoneToChampions,
                    x.TimeEnemySpentControlled,
                    x.JungleMinionsKilled,
                })
                .ToListAsync(cancellationToken);

            // Last timeline frame of each game, for every participant (cumulative stats = end of game values).
            var lastFrames = frameParticipants
                .Where(x => lastFrameIds.Contains(x.LoLGameTimelineFrameId))
                .Select(x => new
                {
                    MatchId = frameById[x.LoLGameTimelineFrameId].MatchId,
                    Timestamp = frameById[x.LoLGameTimelineFrameId].Timestamp,
                    x.ParticipantId,
                    x.ParticipantPUUID,
                    x.Level,
                    x.CurrentGold,
                    x.TotalGold,
                    x.TotalDamageTaken,
                    x.TotalDamageDoneToChampions,
                    x.TimeEnemySpentControlled,
                    x.JungleMinionsKilled,
                })
                .ToList();

            var previousFrames = frameParticipants
                .Where(x => previousFrameIds.Contains(x.LoLGameTimelineFrameId))
                .Select(x => new
                {
                    MatchId = frameById[x.LoLGameTimelineFrameId].MatchId,
                    x.ParticipantPUUID,
                    x.CurrentGold,
                    x.TotalGold,
                })
                .ToList();

            var framesAt20 = frameParticipants
                .Where(x => frameAt20Ids.Contains(x.LoLGameTimelineFrameId))
                .Select(x => new
                {
                    MatchId = frameById[x.LoLGameTimelineFrameId].MatchId,
                    x.ParticipantPUUID,
                    x.TotalGold,
                })
                .ToList();

            // Real team of every participant of the tracked games, tracked or not. Timeline frames only
            // carry a participant index, and deriving the side from it (1-5 = blue) only holds on 5v5
            // queues, which the "all queues" filter does not guarantee.
            var teamByParticipant = (await this.context.LeagueOfLegendsGameParticipants
                .Where(x => trackedMatchIds.Contains(x.MatchId))
                .Select(x => new { x.MatchId, x.Puuid, x.TeamId })
                .ToListAsync(cancellationToken))
                .GroupBy(x => (x.MatchId, x.Puuid))
                .ToDictionary(g => g.Key, g => g.First().TeamId);

            // Riot dropped ParticipantDto.bountyLevel from match-v5 in 2025 and it now stays at 0 on every
            // imported game, so the bounty award is rebuilt from the kill events, where the shutdown gold
            // the victim was worth is still reported.
            var shutdowns = await this.context.LeagueOfLegendsGameTimelineEvents
                .Where(x => trackedMatchIds.Contains(x.MatchId)
                    && x.EventType == "CHAMPION_KILL"
                    && x.VictimPUUID != null
                    && x.ShutdownBounty > 0)
                .Select(x => new { x.MatchId, Puuid = x.VictimPUUID!, ShutdownBounty = x.ShutdownBounty!.Value })
                .ToListAsync(cancellationToken);

            var playerIds = participants.Select(x => x.PlayerId)
                .Union(rankHistory.Select(x => x.PlayerId))
                .Distinct()
                .ToList();

            var players = await this.context.Players
                .Where(x => playerIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, cancellationToken);

            var trackedLookup = participants.ToLookup(x => (x.MatchId, x.Puuid));

            // ------ Awards straight from game participations ------
            // Each of these ranks on the very value it displays, and is left null when the whole dataset
            // is at zero: otherwise the top of the ranking is an arbitrary row holding a meaningless
            // record, which is exactly how a dead Riot field went unnoticed on the bounty award.
            var topPinger = participants.OrderByDescending(x => x.Pings).ThenBy(x => x.MatchId, StringComparer.Ordinal).First();
            if (topPinger.Pings > 0)
            {
                result.PingMachine = BuildAward(players.GetValueOrDefault(topPinger.PlayerId), topPinger.Pings, $"{topPinger.Pings} pings on {topPinger.ChampionName}", topPinger.MatchId, topPinger.GameStart);
            }

            // Dying a lot is not inting if the player contributed: kills fully offset deaths, assists count
            // for half. That correction only breaks ties, so that the award always displays its own ranking
            // key and stays monotonic as the period widens.
            var biggestInter = participants
                .OrderByDescending(x => x.Deaths)
                .ThenByDescending(x => x.Deaths - x.Kills - (x.Assists / 2.0))
                .ThenBy(x => x.MatchId, StringComparer.Ordinal)
                .First();
            if (biggestInter.Deaths > 0)
            {
                result.BiggestInter = BuildAward(players.GetValueOrDefault(biggestInter.PlayerId), biggestInter.Deaths, $"{biggestInter.Kills}/{biggestInter.Deaths}/{biggestInter.Assists} on {biggestInter.ChampionName}", biggestInter.MatchId, biggestInter.GameStart);
            }

            var highestBounty = shutdowns
                .Select(x => new { x.ShutdownBounty, Tracked = trackedLookup[(x.MatchId, x.Puuid)].FirstOrDefault() })
                .Where(x => x.Tracked is not null)
                .OrderByDescending(x => x.ShutdownBounty)
                .ThenBy(x => x.Tracked!.MatchId, StringComparer.Ordinal)
                .FirstOrDefault();

            if (highestBounty is not null)
            {
                result.HighestBounty = BuildAward(players.GetValueOrDefault(highestBounty.Tracked!.PlayerId), highestBounty.ShutdownBounty, $"{highestBounty.ShutdownBounty} gold of bounty cashed in by the enemy on {highestBounty.Tracked.ChampionName}", highestBounty.Tracked.MatchId, highestBounty.Tracked.GameStart);
            }

            var shoppingAddict = participants.OrderByDescending(x => x.ConsumablesPurchased).ThenBy(x => x.MatchId, StringComparer.Ordinal).First();
            if (shoppingAddict.ConsumablesPurchased > 0)
            {
                result.ShoppingAddict = BuildAward(players.GetValueOrDefault(shoppingAddict.PlayerId), shoppingAddict.ConsumablesPurchased, $"{shoppingAddict.ConsumablesPurchased} consumables purchased on {shoppingAddict.ChampionName}", shoppingAddict.MatchId, shoppingAddict.GameStart);
            }

            var oneTrick = participants
                .GroupBy(x => x.PlayerId)
                .Where(g => g.Count() >= MinimumGamesForOneTrick)
                .Select(g => new
                {
                    PlayerId = g.Key,
                    Total = g.Count(),
                    Favorite = g.GroupBy(x => x.ChampionName).OrderByDescending(c => c.Count()).First(),
                })
                .OrderByDescending(x => (double)x.Favorite.Count() / x.Total)
                .ThenBy(x => x.PlayerId)
                .FirstOrDefault();

            if (oneTrick is not null)
            {
                var share = Math.Round(100.0 * oneTrick.Favorite.Count() / oneTrick.Total, 1);
                result.OneTrickPony = BuildAward(players.GetValueOrDefault(oneTrick.PlayerId), share, string.Create(CultureInfo.InvariantCulture, $"{oneTrick.Favorite.Key} played in {oneTrick.Favorite.Count()} of their {oneTrick.Total} games ({share}%)"), null, null);
            }

            // ------ Awards based on timeline frames ------
            var trackedFrames = lastFrames
                .Select(f => new { Frame = f, Tracked = trackedLookup[(f.MatchId, f.ParticipantPUUID)].FirstOrDefault() })
                .Where(x => x.Tracked is not null)
                .ToList();

            // Number of opponents faced in each game, to turn the cumulative CC counter below into an
            // average. Counted from the roster rather than assumed to be five, since the "all queues"
            // filter also lets non 5v5 game modes through.
            var enemyCountByMatchTeam = teamByParticipant
                .GroupBy(x => x.Key.MatchId)
                .ToDictionary(
                    g => g.Key,
                    g => g.GroupBy(x => x.Value).ToDictionary(t => t.Key, t => g.Count() - t.Count()));

            // Riot cumulates this counter over every enemy hit, slows included, so values far above
            // the game duration are expected. Displayed as an average per enemy to stay readable.
            var ccMaster = trackedFrames
                .OrderByDescending(x => x.Frame.TimeEnemySpentControlled)
                .ThenBy(x => x.Frame.MatchId, StringComparer.Ordinal)
                .FirstOrDefault();

            if (ccMaster is not null)
            {
                var enemyCount = EnemyCount(enemyCountByMatchTeam, ccMaster.Frame.MatchId, ccMaster.Tracked!.TeamId);
                var ccSecondsPerEnemy = Math.Round(ccMaster.Frame.TimeEnemySpentControlled / 1000.0 / enemyCount);
                result.CrowdControlMaster = BuildAward(players.GetValueOrDefault(ccMaster.Tracked.PlayerId), ccSecondsPerEnemy, $"Each enemy spent on average {ccSecondsPerEnemy} seconds slowed or controlled by {ccMaster.Tracked.ChampionName}", ccMaster.Frame.MatchId, ccMaster.Tracked.GameStart);
            }

            var punchingBall = trackedFrames
                .Where(x => x.Frame.Timestamp >= FifteenMinutesInMs)
                .OrderByDescending(x => x.Frame.TotalDamageTaken / (x.Frame.Timestamp / 60000.0))
                .ThenBy(x => x.Frame.MatchId, StringComparer.Ordinal)
                .FirstOrDefault();

            if (punchingBall is not null)
            {
                var damagePerMinute = Math.Round(punchingBall.Frame.TotalDamageTaken / (punchingBall.Frame.Timestamp / 60000.0));
                result.PunchingBall = BuildAward(players.GetValueOrDefault(punchingBall.Tracked!.PlayerId), damagePerMinute, $"{damagePerMinute} damage taken per minute on {punchingBall.Tracked.ChampionName}", punchingBall.Frame.MatchId, punchingBall.Tracked.GameStart);
            }

            var pacifist = trackedFrames
                .Where(x => x.Frame.Timestamp >= FifteenMinutesInMs && x.Frame.Level >= MinimumLevelForPacifist)
                .OrderBy(x => x.Frame.TotalDamageDoneToChampions)
                .ThenBy(x => x.Frame.MatchId, StringComparer.Ordinal)
                .FirstOrDefault();

            if (pacifist is not null)
            {
                result.Pacifist = BuildAward(players.GetValueOrDefault(pacifist.Tracked!.PlayerId), pacifist.Frame.TotalDamageDoneToChampions, $"Only {pacifist.Frame.TotalDamageDoneToChampions} damage to champions on {pacifist.Tracked.ChampionName}", pacifist.Frame.MatchId, pacifist.Tracked.GameStart);
            }

            // Players selling their whole inventory right before the nexus falls would fake the award:
            // a gold jump bigger than the gold earned over the final minute means items were sold.
            // Bots share the same placeholder PUUID ("BOT") within a match: grouped instead of a plain
            // ToDictionary, since only real, tracked participants (unique PUUIDs) are ever looked up below.
            var previousFrameLookup = previousFrames
                .GroupBy(x => (x.MatchId, x.ParticipantPUUID))
                .ToDictionary(g => g.Key, g => g.First());

            var squirrel = trackedFrames
                .Where(x => !previousFrameLookup.TryGetValue((x.Frame.MatchId, x.Frame.ParticipantPUUID), out var previous)
                    || x.Frame.CurrentGold - previous.CurrentGold <= x.Frame.TotalGold - previous.TotalGold)
                .OrderByDescending(x => x.Frame.CurrentGold)
                .ThenBy(x => x.Frame.MatchId, StringComparer.Ordinal)
                .FirstOrDefault();
            if (squirrel is not null)
            {
                result.Squirrel = BuildAward(players.GetValueOrDefault(squirrel.Tracked!.PlayerId), squirrel.Frame.CurrentGold, $"Ended the game sitting on {squirrel.Frame.CurrentGold} unspent gold on {squirrel.Tracked.ChampionName}", squirrel.Frame.MatchId, squirrel.Tracked.GameStart);
            }

            var jungleThief = lastFrames
                .Where(x => teamByParticipant.ContainsKey((x.MatchId, x.ParticipantPUUID)))
                .GroupBy(x => new { x.MatchId, Team = teamByParticipant[(x.MatchId, x.ParticipantPUUID)] })
                .SelectMany(team =>
                {
                    var teamMax = team.Max(x => x.JungleMinionsKilled);
                    return team
                        .Where(x => x.JungleMinionsKilled < teamMax && x.JungleMinionsKilled >= MinimumJungleMonstersForThief)
                        .Select(x => new { Frame = x, Tracked = trackedLookup[(x.MatchId, x.ParticipantPUUID)].FirstOrDefault(), TeamMax = teamMax });
                })
                .Where(x => x.Tracked is not null)
                .OrderByDescending(x => x.Frame.JungleMinionsKilled)
                .ThenBy(x => x.Frame.MatchId, StringComparer.Ordinal)
                .FirstOrDefault();

            if (jungleThief is not null)
            {
                result.JungleThief = BuildAward(players.GetValueOrDefault(jungleThief.Tracked!.PlayerId), jungleThief.Frame.JungleMinionsKilled, $"{jungleThief.Frame.JungleMinionsKilled} jungle monsters on {jungleThief.Tracked.ChampionName} without being the jungler (jungler had {jungleThief.TeamMax})", jungleThief.Frame.MatchId, jungleThief.Tracked.GameStart);
            }

            var goldAt20ByMatch = framesAt20
                .Where(x => teamByParticipant.ContainsKey((x.MatchId, x.ParticipantPUUID)))
                .GroupBy(x => x.MatchId)
                .ToDictionary(
                    g => g.Key,
                    g => g.GroupBy(x => teamByParticipant[(x.MatchId, x.ParticipantPUUID)])
                        .ToDictionary(t => t.Key, t => t.Sum(x => x.TotalGold)));

            var comebackKing = participants
                .Where(x => x.Win && goldAt20ByMatch.ContainsKey(x.MatchId))
                .Where(x =>
                {
                    var goldByTeam = goldAt20ByMatch[x.MatchId];

                    if (!goldByTeam.TryGetValue(x.TeamId, out var own))
                    {
                        return false;
                    }

                    return goldByTeam.Where(t => t.Key != x.TeamId).Sum(t => t.Value) - own >= ComebackGoldDeficit;
                })
                .GroupBy(x => x.PlayerId)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key)
                .FirstOrDefault();

            if (comebackKing is not null)
            {
                result.ComebackKing = BuildAward(players.GetValueOrDefault(comebackKing.Key), comebackKing.Count(), $"{comebackKing.Count()} wins after being at least {ComebackGoldDeficit} gold behind at 20 minutes", null, null);
            }

            // ------ Awards based on time and streaks ------
            var nightOwl = participants
                .GroupBy(x => x.PlayerId)
                .Select(g => new
                {
                    PlayerId = g.Key,
                    NightGames = g.Count(x => IsNightGame(x.GameStart)),
                    NightWins = g.Count(x => IsNightGame(x.GameStart) && x.Win),
                })
                .Where(x => x.NightGames > 0)
                .OrderByDescending(x => x.NightGames)
                .ThenBy(x => x.PlayerId)
                .FirstOrDefault();

            if (nightOwl is not null)
            {
                var nightWinRate = Math.Round(100.0 * nightOwl.NightWins / nightOwl.NightGames, 1);
                result.NightOwl = BuildAward(players.GetValueOrDefault(nightOwl.PlayerId), nightOwl.NightGames, string.Create(CultureInfo.InvariantCulture, $"{nightOwl.NightGames} games between midnight and 6 AM ({nightWinRate}% win rate)"), null, null);
            }

            var lossStreak = 0;
            var lossStreakPlayerId = 0;
            DateTime? lossStreakDate = null;

            foreach (var playerGames in participants.GroupBy(x => x.PlayerId))
            {
                var currentStreak = 0;

                foreach (var game in playerGames.OrderBy(x => x.GameStart))
                {
                    if (game.Win)
                    {
                        currentStreak = 0;
                        continue;
                    }

                    currentStreak++;

                    if (currentStreak > lossStreak)
                    {
                        lossStreak = currentStreak;
                        lossStreakPlayerId = playerGames.Key;
                        lossStreakDate = game.GameStart;
                    }
                }
            }

            if (lossStreak > 0)
            {
                result.LongestLossStreak = BuildAward(players.GetValueOrDefault(lossStreakPlayerId), lossStreak, $"{lossStreak} losses in a row", null, lossStreakDate);
            }

            var biggestDrop = 0;
            LoLFunStatDto? emotionalElevator = null;

            foreach (var queueHistory in rankHistory.GroupBy(x => new { x.PlayerId, x.QueueType }))
            {
                var snapshots = queueHistory.OrderBy(x => x.CreatedOn).ToList();

                for (var i = 1; i < snapshots.Count; i++)
                {
                    if (snapshots[i].Tier != snapshots[i - 1].Tier || snapshots[i].Rank != snapshots[i - 1].Rank)
                    {
                        continue;
                    }

                    // Never compare across a ranked season reset (or win/loss reset): placing back in the same
                    // tier/division at 0 LP after ending the previous season at 95 LP is a reset, not a drop.
                    if (!LoLSeasonResolver.SameRankedSeason(
                        seasonById,
                        seasons,
                        (snapshots[i - 1].SeasonId, snapshots[i - 1].CreatedOn, snapshots[i - 1].Wins, snapshots[i - 1].Losses),
                        (snapshots[i].SeasonId, snapshots[i].CreatedOn, snapshots[i].Wins, snapshots[i].Losses)))
                    {
                        continue;
                    }

                    var drop = snapshots[i - 1].LeaguePoints - snapshots[i].LeaguePoints;

                    if (drop > biggestDrop)
                    {
                        biggestDrop = drop;
                        emotionalElevator = BuildAward(players.GetValueOrDefault(queueHistory.Key.PlayerId), drop, $"-{drop} LP in {snapshots[i].Tier} {snapshots[i].Rank} ({queueHistory.Key.QueueType})", null, snapshots[i].CreatedOn);
                    }
                }
            }

            result.EmotionalElevator = emotionalElevator;

            // One entry per tracked team per game: a duo/trio queueing together counts once,
            // and a game with tracked players on both sides counts once per team (one win, one loss).
            var cursedPatch = participants
                .Where(x => !string.IsNullOrEmpty(x.GameVersion))
                .GroupBy(x => (x.MatchId, x.TeamId))
                .Select(g => g.First())
                .GroupBy(x => string.Join('.', x.GameVersion!.Split('.').Take(2)))
                .Where(g => g.Count() >= MinimumGamesForCursedPatch)
                .Select(g => new { Patch = g.Key, Games = g.Count(), Wins = g.Count(x => x.Win) })
                .OrderBy(x => (double)x.Wins / x.Games)
                .ThenBy(x => x.Patch, StringComparer.Ordinal)
                .FirstOrDefault();

            if (cursedPatch is not null)
            {
                var winRate = Math.Round(100.0 * cursedPatch.Wins / cursedPatch.Games, 1);
                result.CursedPatch = BuildAward(null, winRate, string.Create(CultureInfo.InvariantCulture, $"Patch {cursedPatch.Patch}: {cursedPatch.Wins} wins out of {cursedPatch.Games} games ({winRate}% win rate)"), null, null);
            }

            return result;
        }

        /// <summary>
        /// Tells whether a game was started between midnight and 6 AM on the players' wall clock,
        /// rather than on the UTC clock the date is stored in.
        /// </summary>
        /// <param name="gameStart">Game start, in UTC.</param>
        /// <returns>True when the game started during the night.</returns>
        private static bool IsNightGame(DateTime gameStart)
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(gameStart, DateTimeKind.Utc), PlayersTimeZone).Hour < 6;
        }

        /// <summary>
        /// Number of opponents a team faced in a game, falling back to one so that per enemy averages
        /// never divide by zero on a game whose roster could not be resolved.
        /// </summary>
        /// <param name="enemyCountByMatchTeam">Opponent count, per match then per team.</param>
        /// <param name="matchId">Match ID.</param>
        /// <param name="teamId">Team ID.</param>
        /// <returns>Number of opponents faced.</returns>
        private static int EnemyCount(Dictionary<string, Dictionary<int, int>> enemyCountByMatchTeam, string matchId, int teamId)
        {
            if (enemyCountByMatchTeam.TryGetValue(matchId, out var byTeam) && byTeam.TryGetValue(teamId, out var count) && count > 0)
            {
                return count;
            }

            return 1;
        }

        private static LoLFunStatDto BuildAward(Player? player, double value, string? detail, string? matchId, DateTime? gameDate)
        {
            return new LoLFunStatDto
            {
                Player = player,
                Value = value,
                Detail = detail,
                MatchId = matchId,
                GameDate = gameDate,
            };
        }
    }
}
