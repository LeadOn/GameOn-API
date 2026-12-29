// <copyright file="GetSummonerRankHistoryQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Queries.GetSummonerRankHistory
{
    using System.Globalization;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetSummonerRankHistoryQueryHandler class.
    /// </summary>
    public class GetSummonerRankHistoryQueryHandler : IRequestHandler<GetSummonerRankHistoryQuery, IEnumerable<LeagueOfLegendsRankHistory>>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetSummonerRankHistoryQueryHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public GetSummonerRankHistoryQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <summary>
        /// Fills every period (day/week/month) of the window with a rank snapshot: the real one if
        /// the rank changed during that period, otherwise the last known rank carried forward within
        /// the same ranked season — a queue not being played for a while must not leave gaps inside a
        /// season, and an old season's rank must never carry across a ranked season reset.
        /// </summary>
        /// <param name="history">One queue's snapshots, oldest first.</param>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="since">Start of the window (UTC).</param>
        /// <param name="now">End of the window (UTC).</param>
        /// <param name="granularity">Bucket granularity.</param>
        /// <returns>The bucketed series.</returns>
        public static List<LeagueOfLegendsRankHistory> FillGaps(
            List<LeagueOfLegendsRankHistory> history,
            IReadOnlyList<LoLSeason> seasons,
            DateTime since,
            DateTime now,
            LoLRankHistoryGranularity granularity)
        {
            var seasonById = seasons.ToDictionary(x => x.Id);
            var buckets = new List<(long Key, DateTime RepresentativeDate)>();

            for (var day = since.Date; day <= now.Date; day = day.AddDays(1))
            {
                var key = GetBucketKey(day, granularity);

                if (buckets.Count > 0 && buckets[^1].Key == key)
                {
                    buckets[^1] = (key, day);
                }
                else
                {
                    buckets.Add((key, day));
                }
            }

            var results = new List<LeagueOfLegendsRankHistory>();
            LeagueOfLegendsRankHistory? lastKnown = null;
            var historyIndex = 0;

            foreach (var bucket in buckets)
            {
                // Entries older than this bucket only update the carry-forward reference.
                while (historyIndex < history.Count && GetBucketKey(history[historyIndex].CreatedOn, granularity) < bucket.Key)
                {
                    lastKnown = history[historyIndex];
                    historyIndex++;
                }

                LeagueOfLegendsRankHistory? localLatest = null;

                while (historyIndex < history.Count && GetBucketKey(history[historyIndex].CreatedOn, granularity) == bucket.Key)
                {
                    localLatest = history[historyIndex];
                    historyIndex++;
                }

                if (localLatest is not null)
                {
                    lastKnown = localLatest;
                    results.Add(localLatest);
                }
                else if (lastKnown is not null)
                {
                    if (seasons.Count > 0)
                    {
                        var bucketEnd = bucket.RepresentativeDate.Date.AddDays(1).AddTicks(-1);
                        if (bucketEnd > now)
                        {
                            bucketEnd = now;
                        }

                        var lastSeason = LoLSeasonResolver.RankedSeasonOf(seasonById, seasons, lastKnown.SeasonId, lastKnown.CreatedOn);
                        var bucketSeason = LoLSeasonResolver.CurrentRankedSeason(seasons, bucketEnd);

                        if (!string.Equals(lastSeason, bucketSeason, StringComparison.Ordinal))
                        {
                            lastKnown = null;
                            continue;
                        }
                    }

                    results.Add(new LeagueOfLegendsRankHistory
                    {
                        PlayerId = lastKnown.PlayerId,
                        QueueType = lastKnown.QueueType,
                        Tier = lastKnown.Tier,
                        Rank = lastKnown.Rank,
                        LeaguePoints = lastKnown.LeaguePoints,
                        Wins = lastKnown.Wins,
                        Losses = lastKnown.Losses,
                        HotStreak = lastKnown.HotStreak,
                        Veteran = lastKnown.Veteran,
                        FreshBlood = lastKnown.FreshBlood,
                        Inactive = lastKnown.Inactive,
                        SeasonId = lastKnown.SeasonId,
                        CreatedOn = bucket.RepresentativeDate,
                    });
                }
            }

            return results;
        }

        /// <summary>
        /// Resolves the UTC window (<c>since</c>, <c>until</c>) for a bucketed history query: when filtered to a
        /// specific split or ranked season without an explicit <paramref name="days"/> count, spans that season's
        /// own dates (capped at <paramref name="now"/>) instead of a rolling window from today.
        /// </summary>
        /// <param name="granularity">Bucket granularity.</param>
        /// <param name="days">Optional rolling day count.</param>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="allowedSeasonIds">Optional filtered split IDs.</param>
        /// <param name="now">Current UTC time.</param>
        /// <returns>The resolved window, or null when the filtered season has not started yet.</returns>
        public static (DateTime Since, DateTime Until)? ResolveBucketWindow(
            LoLRankHistoryGranularity granularity,
            int? days,
            IReadOnlyList<LoLSeason> seasons,
            HashSet<int>? allowedSeasonIds,
            DateTime now)
        {
            if (allowedSeasonIds is not null && days is null)
            {
                var matched = seasons.Where(x => allowedSeasonIds.Contains(x.Id)).ToList();
                if (matched.Count > 0)
                {
                    var seasonStart = matched.Min(x => x.StartsOn);
                    if (seasonStart > now)
                    {
                        return null;
                    }

                    var seasonEnd = matched.Max(x => x.EndsOn);
                    return (seasonStart, seasonEnd < now ? seasonEnd : now);
                }
            }

            var resolvedDays = days ?? granularity switch
            {
                LoLRankHistoryGranularity.Day => 21,
                LoLRankHistoryGranularity.Week => 90,
                LoLRankHistoryGranularity.Month => 365,
                _ => 30,
            };

            return (now.AddDays(-resolvedDays), now);
        }

        /// <inheritdoc />
        public async Task<IEnumerable<LeagueOfLegendsRankHistory>> Handle(GetSummonerRankHistoryQuery request, CancellationToken cancellationToken)
        {
            var seasons = await this.context.LeagueOfLegendsSeasons
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var allowedSeasonIds = ResolveFilterSeasonIds(request, seasons);
            if (allowedSeasonIds is { Count: 0 })
            {
                return new List<LeagueOfLegendsRankHistory>();
            }

            if (request.Granularity is not null)
            {
                return await this.GetBucketedHistory(request, seasons, allowedSeasonIds, cancellationToken);
            }

            var limit = request.Limit ?? 50;
            var solo = await LoLRankHistoryDeduplicator.OnePerGame(this.QueueHistory(request.PlayerId, "RANKED_SOLO_5x5", allowedSeasonIds), limit, cancellationToken);
            var flex = await LoLRankHistoryDeduplicator.OnePerGame(this.QueueHistory(request.PlayerId, "RANKED_FLEX_SR", allowedSeasonIds), limit, cancellationToken);

            return solo.Concat(flex).OrderBy(x => x.CreatedOn).ToList();
        }

        private static HashSet<int>? ResolveFilterSeasonIds(GetSummonerRankHistoryQuery request, IReadOnlyList<LoLSeason> seasons)
        {
            if (request.SeasonId is int seasonId)
            {
                return new HashSet<int> { seasonId };
            }

            if (!string.IsNullOrWhiteSpace(request.RankedSeason))
            {
                return LoLSeasonResolver.SeasonIdsOfRankedSeason(seasons, request.RankedSeason);
            }

            return null;
        }

        /// <summary>
        /// Builds a comparable key that groups a date down to the given granularity's period.
        /// </summary>
        private static long GetBucketKey(DateTime date, LoLRankHistoryGranularity granularity)
        {
            return granularity switch
            {
                LoLRankHistoryGranularity.Day => (date.Year * 10000L) + (date.Month * 100) + date.Day,
                LoLRankHistoryGranularity.Week => (ISOWeek.GetYear(date) * 100L) + ISOWeek.GetWeekOfYear(date),
                LoLRankHistoryGranularity.Month => (date.Year * 100L) + date.Month,
                _ => throw new ArgumentOutOfRangeException(nameof(granularity), granularity, null),
            };
        }

        /// <summary>
        /// Keeps only the last snapshot of each period (day/week/month) per queue, over a rolling window,
        /// carrying the last known rank forward into periods without a new snapshot within the same ranked season.
        /// </summary>
        private async Task<IEnumerable<LeagueOfLegendsRankHistory>> GetBucketedHistory(
            GetSummonerRankHistoryQuery request,
            IReadOnlyList<LoLSeason> seasons,
            HashSet<int>? allowedSeasonIds,
            CancellationToken cancellationToken)
        {
            var granularity = request.Granularity!.Value;
            var window = ResolveBucketWindow(granularity, request.Days, seasons, allowedSeasonIds, DateTime.UtcNow);
            if (window is null)
            {
                return new List<LeagueOfLegendsRankHistory>();
            }

            var (since, until) = window.Value;

            var soloQuery = this.context.LeagueOfLegendsRankHistory
                .AsNoTracking()
                .Where(x => x.PlayerId == request.PlayerId && x.QueueType == "RANKED_SOLO_5x5");
            var flexQuery = this.context.LeagueOfLegendsRankHistory
                .AsNoTracking()
                .Where(x => x.PlayerId == request.PlayerId && x.QueueType == "RANKED_FLEX_SR");

            if (allowedSeasonIds is not null)
            {
                soloQuery = soloQuery.Where(x => x.SeasonId != null && allowedSeasonIds.Contains(x.SeasonId.Value));
                flexQuery = flexQuery.Where(x => x.SeasonId != null && allowedSeasonIds.Contains(x.SeasonId.Value));
            }

            var soloHistory = await soloQuery.OrderBy(x => x.CreatedOn).ToListAsync(cancellationToken);
            var flexHistory = await flexQuery.OrderBy(x => x.CreatedOn).ToListAsync(cancellationToken);

            return FillGaps(soloHistory, seasons, since, until, granularity)
                .Concat(FillGaps(flexHistory, seasons, since, until, granularity))
                .OrderBy(x => x.CreatedOn)
                .ToList();
        }

        /// <summary>
        /// One queue's snapshots of a player, newest first, read as a stream (see <see cref="LoLRankHistoryDeduplicator"/>).
        /// </summary>
        private IAsyncEnumerable<LeagueOfLegendsRankHistory> QueueHistory(int playerId, string queueType, HashSet<int>? allowedSeasonIds)
        {
            var query = this.context.LeagueOfLegendsRankHistory
                .AsNoTracking()
                .Where(x => x.PlayerId == playerId && x.QueueType == queueType);

            if (allowedSeasonIds is not null)
            {
                query = query.Where(x => x.SeasonId != null && allowedSeasonIds.Contains(x.SeasonId.Value));
            }

            return query
                .OrderByDescending(x => x.CreatedOn)
                .AsAsyncEnumerable();
        }
    }
}
