// <copyright file="LoLSeasonSummaryBuilder.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Services
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Domain;

    /// <summary>
    /// Builds an account's ranks season by season from what is stored: the rows of <see cref="LoLRankedSeason"/>
    /// (the League client, an admin, OP.GG) and JungleDiff's own rank readings. The fronts read the result as it
    /// is: every value says its source, nothing is left to compute.
    /// </summary>
    /// <remarks>
    /// A split's peak is the higher of its row's and of the highest reading taken within its dates (a reading
    /// carries LP, the client's peak does not). Its end is its row's, else, once it is over, the last reading
    /// taken within its dates. A ranked season's peak is the highest of its splits', its end the end of its last
    /// split, its lowest the lowest reading taken within its dates: the lowest is never stored anywhere else.
    /// </remarks>
    public static class LoLSeasonSummaryBuilder
    {
        /// <summary>
        /// The source of a value read from JungleDiff's rank readings.
        /// </summary>
        public const string SnapshotSource = "snapshots";

        /// <summary>
        /// Builds the summary.
        /// </summary>
        /// <param name="seasons">Every season of the catalogue.</param>
        /// <param name="rows">The account's rows.</param>
        /// <param name="snapshots">The account's rank readings.</param>
        /// <param name="now">The time of the request (UTC).</param>
        /// <returns>The ranks by queue, then by ranked season, the latest first.</returns>
        public static LoLRankedSeasonsDto Build(
            IReadOnlyList<LoLSeason> seasons,
            IReadOnlyList<LoLRankedSeason> rows,
            IReadOnlyList<LoLRankSnapshot> snapshots,
            DateTime now)
        {
            var result = new LoLRankedSeasonsDto();
            var ordered = seasons.OrderBy(x => x.Id).ToList();

            foreach (var queueType in LoLRankOrder.RankedQueues)
            {
                var queueRows = rows.Where(x => x.QueueType == queueType).ToDictionary(x => x.SeasonId);
                var queueSnapshots = snapshots
                    .Where(x => x.QueueType == queueType && LoLRankOrder.Tier(x.Tier) is not null)
                    .OrderBy(x => x.CreatedOn)
                    .ToList();

                var rankedSeasons = new List<LoLRankedSeasonDto>();
                foreach (var group in ordered.GroupBy(x => x.RankedSeason))
                {
                    var splits = group.OrderBy(x => x.Id).ToList();
                    var startsOn = splits.Min(x => x.StartsOn);
                    var endsOn = splits.Max(x => x.EndsOn);
                    var current = startsOn <= now && now <= endsOn;

                    var splitDtos = new List<LoLSeasonSplitDto>();
                    foreach (var split in splits)
                    {
                        var dto = Split(split, queueRows.GetValueOrDefault(split.Id), Within(queueSnapshots, split.StartsOn, split.EndsOn), now);
                        if (dto is not null)
                        {
                            splitDtos.Add(dto);
                        }
                    }

                    var seasonSnapshots = Within(queueSnapshots, startsOn, endsOn);
                    if (splitDtos.Count == 0 && seasonSnapshots.Count == 0)
                    {
                        continue;
                    }

                    var last = splitDtos.LastOrDefault();
                    rankedSeasons.Add(new LoLRankedSeasonDto
                    {
                        Name = group.Key,
                        Current = current,
                        StartsOn = startsOn,
                        EndsOn = endsOn,
                        Peak = Highest(splitDtos.Select(x => x.Peak)),
                        End = !current && last is not null && last.SeasonId == splits[^1].Id ? last.End : null,
                        Lowest = seasonSnapshots.Count == 0 ? null : FromSnapshot(seasonSnapshots.MinBy(Score)!),
                        Splits = splitDtos.OrderByDescending(x => x.SeasonId).ToList(),
                    });
                }

                if (rankedSeasons.Count > 0)
                {
                    result.Queues.Add(new LoLRankedSeasonQueueDto
                    {
                        QueueType = queueType,
                        Seasons = rankedSeasons.OrderByDescending(x => x.StartsOn).ToList(),
                    });
                }
            }

            return result;
        }

        private static LoLSeasonSplitDto? Split(LoLSeason split, LoLRankedSeason? row, List<LoLRankSnapshot> snapshots, DateTime now)
        {
            var current = split.StartsOn <= now && now <= split.EndsOn;

            var rowPeak = FromRow(row?.HighestTier, row?.HighestDivision, row?.HighestLp, row?.Source);
            var readPeak = snapshots.Count == 0 ? null : FromSnapshot(snapshots.MaxBy(Score)!);
            var peak = Highest(new[] { rowPeak, readPeak });

            LoLSeasonRankDto? end = null;
            if (!current)
            {
                end = FromRow(row?.EndTier, row?.EndDivision, row?.EndLp, row?.Source)
                    ?? (snapshots.Count == 0 || split.EndsOn > now ? null : FromSnapshot(snapshots[^1]));
            }

            if (peak is null && end is null)
            {
                return null;
            }

            return new LoLSeasonSplitDto
            {
                SeasonId = split.Id,
                Name = LoLSeasonCatalog.SplitName(split),
                StartsOn = split.StartsOn,
                EndsOn = split.EndsOn,
                Current = current,
                Peak = peak,
                End = end,
            };
        }

        private static List<LoLRankSnapshot> Within(List<LoLRankSnapshot> snapshots, DateTime from, DateTime to)
            => snapshots.Where(x => x.CreatedOn >= from && x.CreatedOn <= to).ToList();

        private static long Score(LoLRankSnapshot snapshot)
            => LoLRankOrder.Score(LoLRankOrder.Tier(snapshot.Tier)!, snapshot.Rank, snapshot.LeaguePoints);

        private static long Score(LoLSeasonRankDto rank)
            => LoLRankOrder.Score(rank.Tier, rank.Division, rank.Lp);

        // The higher rank; on a tie the first given (a row before a reading).
        private static LoLSeasonRankDto? Highest(IEnumerable<LoLSeasonRankDto?> ranks)
        {
            LoLSeasonRankDto? best = null;
            foreach (var rank in ranks)
            {
                if (rank is not null && (best is null || Score(rank) > Score(best)))
                {
                    best = rank;
                }
            }

            return best;
        }

        private static LoLSeasonRankDto? FromRow(string? tier, string? division, int? lp, string? source)
        {
            var read = LoLRankOrder.Tier(tier);
            return read is null || source is null
                ? null
                : new LoLSeasonRankDto { Tier = read, Division = LoLRankOrder.Shown(read, division), Lp = lp, Source = source };
        }

        private static LoLSeasonRankDto FromSnapshot(LoLRankSnapshot snapshot)
        {
            var tier = LoLRankOrder.Tier(snapshot.Tier)!;
            return new LoLSeasonRankDto
            {
                Tier = tier,
                Division = LoLRankOrder.Shown(tier, snapshot.Rank),
                Lp = snapshot.LeaguePoints,
                Source = SnapshotSource,
            };
        }
    }
}
