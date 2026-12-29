// <copyright file="GetAllLeaguePlayersQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Queries.GetAllLeaguePlayers
{
    using GameOn.Application.Common.Players;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetAllLeaguePlayersQueryHandler class.
    /// </summary>
    public class GetAllLeaguePlayersQueryHandler : IRequestHandler<GetAllLeaguePlayersQuery, IEnumerable<PlayerDto>>
    {
        // Match-v5 queue IDs for the two ranked queues (see GetLoLGlobalStatsQueryHandler, which uses the
        // same constants). league-v4's RANKED_SOLO_5x5 / RANKED_FLEX_SR QueueType strings, used for the
        // rank history below, don't line up with these — the two Riot APIs don't share identifiers.
        private const int SoloQueueId = 420;
        private const int FlexQueueId = 440;

        private const string SoloQueueType = "RANKED_SOLO_5x5";
        private const string FlexQueueType = "RANKED_FLEX_SR";

        private const int RecentFormGameCount = 5;

        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetAllLeaguePlayersQueryHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public GetAllLeaguePlayersQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc />
        public async Task<IEnumerable<PlayerDto>> Handle(GetAllLeaguePlayersQuery request, CancellationToken cancellationToken)
        {
            // Crew accounts only unless the caller asks otherwise: this list is the crew's ladder, and an
            // account outside the crew is one whose numbers we deliberately stopped counting.
            // One entry per account, smurfs included: rank, LP delta and recent form are per account by
            // nature — a smurf sits on its own ladder — so merging them into the owner's card would be
            // meaningless. Each entry carries PrimaryPlayerId, which is what a caller needs to nest a
            // smurf under its owner; IncludeSmurfs = false drops them for callers that want members only.
            var playersQuery = this.context.Players.Include(x => x.TournamentsWon).AsQueryable();

            if (!request.IncludeSmurfs)
            {
                playersQuery = playersQuery.PrimariesOnly();
            }

            if (!request.IncludeOutOfCrew)
            {
                playersQuery = playersQuery.InCrewOnly();
            }

            var playersInDb = await playersQuery.Where(x => x.Archived == request.Archived && x.RiotGamesPUUID != null).Select(x => new PlayerDto(x)).ToListAsync(cancellationToken);

            var playerIds = playersInDb.Select(x => x.Id).ToList();

            // Every rank snapshot (league-v4's sparse change log, see UpdatePlayerSummonerCommandHandler:
            // a row is only inserted when tier/rank/LP actually changed) for the tracked players and
            // ranked queues, newest first so both the current rank and the 7-day baseline can be read off
            // the same in-memory list per player/queue below.
            var rankHistory = await this.context.LeagueOfLegendsRankHistory
                .Where(x => playerIds.Contains(x.PlayerId) && (x.QueueType == SoloQueueType || x.QueueType == FlexQueueType))
                .OrderByDescending(x => x.CreatedOn)
                .ToListAsync(cancellationToken);

            // Every ranked Solo/Duo or Flex participation for the tracked players, newest first, just
            // enough to read off the last 5 results per player/queue below. Remakes and empty-champion
            // placeholders (failed imports) are excluded, same filter as GetLoLGlobalStatsQueryHandler.
            var recentGames = await this.context.LeagueOfLegendsGameParticipants
                .Where(x => x.PlayerId != null
                    && playerIds.Contains(x.PlayerId.Value)
                    && x.ChampionName != string.Empty
                    && !x.Game.IsRemake
                    && (x.Game.QueueId == SoloQueueId || x.Game.QueueId == FlexQueueId))
                .OrderByDescending(x => x.Game.GameStart)
                .Select(x => new { x.PlayerId, x.Game.QueueId, x.Win })
                .ToListAsync(cancellationToken);

            var now = DateTime.UtcNow;
            var sevenDaysAgo = now.AddDays(-7);

            var seasons = await this.context.LeagueOfLegendsSeasons
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var mainChampionByPlayer = await this.GetMainChampions(playerIds, cancellationToken);

            foreach (var player in playersInDb)
            {
                var soloHistory = rankHistory.Where(x => x.PlayerId == player.Id && x.QueueType == SoloQueueType).ToList();
                var flexHistory = rankHistory.Where(x => x.PlayerId == player.Id && x.QueueType == FlexQueueType).ToList();

                player.LeagueOfLegendsSoloRank = LoLSeasonResolver.LatestInCurrentRankedSeason(soloHistory, seasons, now);
                player.LeagueOfLegendsFlexRank = LoLSeasonResolver.LatestInCurrentRankedSeason(flexHistory, seasons, now);

                player.LpChange7DaysSolo = GetLpChange7Days(soloHistory, seasons, now, sevenDaysAgo);
                player.LpChange7DaysFlex = GetLpChange7Days(flexHistory, seasons, now, sevenDaysAgo);

                // Newest first coming out of the query above, and kept that way: the front renders the
                // form squares most-recent first, so no side re-orders the series.
                player.RecentFormSolo = recentGames
                    .Where(x => x.PlayerId == player.Id && x.QueueId == SoloQueueId)
                    .Take(RecentFormGameCount)
                    .Select(x => x.Win)
                    .ToList();

                player.RecentFormFlex = recentGames
                    .Where(x => x.PlayerId == player.Id && x.QueueId == FlexQueueId)
                    .Take(RecentFormGameCount)
                    .Select(x => x.Win)
                    .ToList();

                player.MainChampionName = mainChampionByPlayer.GetValueOrDefault(player.Id);
            }

            return playersInDb;
        }

        /// <summary>
        /// Compares the current ranked season's most recent rank snapshot against the last one in the same ranked
        /// season at or before <paramref name="sevenDaysAgo"/>.
        /// </summary>
        /// <param name="queueHistoryDescending">A single queue's rank history for one player, newest first.</param>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="now">Current UTC time.</param>
        /// <param name="sevenDaysAgo">The 7-day-ago cutoff, in the same clock as <see cref="LeagueOfLegendsRankHistory.CreatedOn"/> (UTC).</param>
        /// <returns>The LP change, or null when there's no snapshot on one side of the window within the active ranked season, or the tier/rank isn't placeable on the scale.</returns>
        private static int? GetLpChange7Days(
            List<LeagueOfLegendsRankHistory> queueHistoryDescending,
            IReadOnlyList<LoLSeason> seasons,
            DateTime now,
            DateTime sevenDaysAgo)
        {
            var current = LoLSeasonResolver.LatestInCurrentRankedSeason(queueHistoryDescending, seasons, now);
            if (current is null)
            {
                return null;
            }

            var seasonById = seasons.ToDictionary(x => x.Id);
            var baseline = queueHistoryDescending.FirstOrDefault(x =>
                x.CreatedOn <= sevenDaysAgo
                && LoLSeasonResolver.SameRankedSeason(
                    seasonById,
                    seasons,
                    (x.SeasonId, x.CreatedOn, x.Wins, x.Losses),
                    (current.SeasonId, current.CreatedOn, current.Wins, current.Losses)));

            if (baseline is null)
            {
                return null;
            }

            var currentLp = LoLRankScaleCalculator.NormalizedLp(current.Tier, current.Rank, current.LeaguePoints);
            var baselineLp = LoLRankScaleCalculator.NormalizedLp(baseline.Tier, baseline.Rank, baseline.LeaguePoints);

            if (currentLp is null || baselineLp is null)
            {
                return null;
            }

            return currentLp.Value - baselineLp.Value;
        }

        /// <summary>
        /// The champion each account played the most over the last rolling month, every queue combined: the
        /// first entry of <c>PerformanceStats.ChampionStats</c> that <c>GET lol/summoner/{id}?period=Month</c>
        /// would return, for the whole list at once. Same cutoff, same games (see
        /// <see cref="LoLPerformanceQueueFilter"/>) and same ordering as GetLeaguePlayerByIdQueryHandler.
        /// </summary>
        /// <param name="playerIds">Accounts to look up.</param>
        /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
        /// <returns>Main champion name by player ID. Accounts without any game over the month are absent.</returns>
        private async Task<Dictionary<int, string>> GetMainChampions(List<int> playerIds, CancellationToken cancellationToken)
        {
            // period=Month on the profile, to the tick: a calendar month back, in UTC like GameStart.
            var monthAgo = DateTime.UtcNow.AddMonths(-1);

            // The queue exclusion is resolved on the queue referential (a few dozen rows) rather than on every
            // game, so that it runs in SQL and only the games that count come back.
            var excludedQueueIds = (await this.context.LeagueOfLegendsQueues
                    .Select(x => new { x.Id, x.Map, x.Description })
                    .ToListAsync(cancellationToken))
                .Where(x => LoLPerformanceQueueFilter.IsExcluded(x.Map, x.Description))
                .Select(x => x.Id)
                .ToList();

            // One query for the whole list. Grouped in memory rather than in SQL, like on the profile: SQL
            // Server's case-insensitive collation would fold two spellings of a champion name into one group
            // and return either spelling, where the profile keeps them apart.
            var games = await this.context.LeagueOfLegendsGameParticipants
                .Where(x => x.PlayerId != null
                    && playerIds.Contains(x.PlayerId.Value)
                    && x.ChampionName != string.Empty
                    && x.Game.Queue != null
                    && !x.Game.IsRemake
                    && x.Game.GameStart >= monthAgo
                    && !excludedQueueIds.Contains(x.Game.QueueId!.Value))
                .Select(x => new { PlayerId = x.PlayerId!.Value, x.ChampionName, x.Win })
                .ToListAsync(cancellationToken);

            // Most games first, then the best win rate (rounded as the profile displays it, so that a tie
            // there is a tie here), then the name, ordinal: the exact ordering of ChampionStats.
            return games
                .GroupBy(x => x.PlayerId)
                .ToDictionary(
                    player => player.Key,
                    player => player
                        .GroupBy(x => x.ChampionName)
                        .Select(champion => new
                        {
                            ChampionName = champion.Key,
                            GamesPlayed = champion.Count(),
                            WinRate = Math.Round(100.0 * champion.Count(x => x.Win) / champion.Count(), 1),
                        })
                        .OrderByDescending(x => x.GamesPlayed)
                        .ThenByDescending(x => x.WinRate)
                        .ThenBy(x => x.ChampionName, StringComparer.Ordinal)
                        .First()
                        .ChampionName);
        }
    }
}
