// <copyright file="LoLSeasonSummaryBuilder.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Services
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Domain;

    /// <summary>
    /// Builds an account's ranks season by season from what is stored: the rows of <see cref="LoLRankedSeason"/>
    /// (the League client, an admin, OP.GG), JungleDiff's own rank readings and JungleDiff's ranked matches. The
    /// fronts read the result as it is: every value says its source, nothing is left to compute.
    /// </summary>
    /// <remarks>
    /// JungleDiff's own readings take priority over OP.GG whenever they are at least as recent or complete:
    /// on a peak tie JungleDiff wins over OP.GG, a fresher snapshot beats an older OP.GG end, live Riot W/L from
    /// snapshots beat stale OP.GG counts, and JungleDiff's per-queue main champion beats OP.GG's mixed Solo+Flex
    /// main whenever JungleDiff covers the season or has more games. Admin edits and League client readings stay
    /// authoritative above both.
    /// </remarks>
    public static class LoLSeasonSummaryBuilder
    {
        /// <summary>
        /// The source of a value read from JungleDiff's rank readings.
        /// </summary>
        public const string SnapshotSource = "snapshots";

        // Minimum share of a season's ranked games JungleDiff must hold before its exact per-queue main champion
        // replaces OP.GG's mixed Solo+Flex main champion when OP.GG reports a higher game count.
        private const double FullCoverageThreshold = 0.9;

        /// <summary>
        /// Builds the summary.
        /// </summary>
        /// <param name="seasons">Every season of the catalogue.</param>
        /// <param name="rows">The account's rows.</param>
        /// <param name="snapshots">The account's rank readings.</param>
        /// <param name="now">The time of the request (UTC).</param>
        /// <param name="games">Optional ranked games tracked by JungleDiff for per-queue main champion derivation.</param>
        /// <returns>The ranks by queue, then by ranked season, the latest first.</returns>
        public static LoLRankedSeasonsDto Build(
            IReadOnlyList<LoLSeason> seasons,
            IReadOnlyList<LoLRankedSeason> rows,
            IReadOnlyList<LoLRankSnapshot> snapshots,
            DateTime now,
            IReadOnlyList<LoLRankedGameEntry>? games = null)
        {
            var result = new LoLRankedSeasonsDto();
            var ordered = seasons.OrderBy(x => x.Id).ToList();
            var allGames = games ?? Array.Empty<LoLRankedGameEntry>();

            foreach (var queueType in LoLRankOrder.RankedQueues)
            {
                var queueRows = rows.Where(x => x.QueueType == queueType).ToDictionary(x => x.SeasonId);
                var queueSnapshots = snapshots
                    .Where(x => x.QueueType == queueType && LoLRankOrder.Tier(x.Tier) is not null)
                    .OrderBy(x => x.CreatedOn)
                    .ToList();
                var queueGames = allGames
                    .Where(x => x.QueueType == queueType)
                    .Select(x => (Game: x, SeasonId: LoLSeasonResolver.ResolveSeason(ordered, x.GameStart)?.Id))
                    .Where(x => x.SeasonId is not null)
                    .ToList();

                var rankedSeasons = new List<LoLRankedSeasonDto>();
                foreach (var group in ordered.GroupBy(x => x.RankedSeason))
                {
                    var splits = group.OrderBy(x => x.Id).ToList();
                    var splitIds = splits.Select(x => x.Id).ToHashSet();
                    var startsOn = splits.Min(x => x.StartsOn);
                    var endsOn = splits.Max(x => x.EndsOn);
                    var current = startsOn <= now && now <= endsOn;

                    var splitDtos = new List<LoLSeasonSplitDto>();
                    foreach (var split in splits)
                    {
                        var splitSnaps = ForSplit(queueSnapshots, split, ordered);
                        var splitGames = queueGames
                            .Where(x => x.SeasonId == split.Id)
                            .Select(x => x.Game)
                            .ToList();

                        var dto = Split(split, queueRows.GetValueOrDefault(split.Id), splitSnaps, splitGames, now);
                        if (dto is not null)
                        {
                            splitDtos.Add(dto);
                        }
                    }

                    var seasonSnapshots = ForSeason(queueSnapshots, splitIds, startsOn, endsOn, ordered);
                    if (splitDtos.Count == 0 && seasonSnapshots.Count == 0)
                    {
                        continue;
                    }

                    // Once the whole ranked season is over, its end is the last split's end; if the account was
                    // inactive during the last split of a no-reset year (e.g. 2026 Split 3), its rank carried over
                    // from the last split it played, so fall back to that split's end (or the season's last reading).
                    LoLSeasonRankDto? seasonEnd = null;
                    if (!current && endsOn <= now)
                    {
                        var last = splitDtos.LastOrDefault();
                        seasonEnd = last is not null && last.SeasonId == splits[^1].Id && last.End is not null
                            ? last.End
                            : splitDtos.LastOrDefault(x => x.End is not null)?.End
                                ?? (seasonSnapshots.Count == 0 ? null : FromSnapshot(seasonSnapshots[^1]));
                    }

                    var seasonSnapRecord = RecordFromSnapshots(seasonSnapshots);
                    var bestSplitRecord = splitDtos
                        .Where(x => x.Wins is not null || x.Losses is not null)
                        .Select(x => (Wins: x.Wins ?? 0, Losses: x.Losses ?? 0))
                        .OrderByDescending(x => x.Wins + x.Losses)
                        .FirstOrDefault();
                    var splitRecord = splitDtos.Any(x => x.Wins is not null || x.Losses is not null)
                        ? ((int Wins, int Losses)?)bestSplitRecord
                        : null;
                    var seasonRecord = PickRecord(seasonSnapRecord, splitRecord, rowIsAdmin: false);

                    var seasonGames = queueGames
                        .Where(x => splitIds.Contains(x.SeasonId!.Value))
                        .Select(x => x.Game)
                        .ToList();
                    var seasonJgMain = MainChampionFromGames(seasonGames);
                    var splitRowMain = splits
                        .Select(s => queueRows.GetValueOrDefault(s.Id))
                        .Where(r => r is not null && !string.IsNullOrEmpty(r.MainChampionName))
                        .OrderByDescending(r => r!.MainChampionGames ?? 0)
                        .ThenByDescending(r => r!.SeasonId)
                        .FirstOrDefault();
                    var seasonRowMain = MainChampionFromRow(splitRowMain);
                    var expectedSeasonGames = seasonRecord is { } rec ? rec.Wins + rec.Losses : 0;
                    var seasonMain = PickMainChampion(
                        seasonJgMain,
                        seasonRowMain,
                        expectedSeasonGames,
                        rowIsAdmin: splitRowMain?.Source == LoLRankedSeason.AdminSource);

                    rankedSeasons.Add(new LoLRankedSeasonDto
                    {
                        Name = group.Key,
                        Current = current,
                        StartsOn = startsOn,
                        EndsOn = endsOn,
                        Peak = Highest(splitDtos.Select(x => x.Peak)),
                        End = seasonEnd,
                        Lowest = seasonSnapshots.Count == 0 ? null : FromSnapshot(seasonSnapshots.MinBy(Score)!),
                        Wins = seasonRecord?.Wins,
                        Losses = seasonRecord?.Losses,
                        MainChampionId = seasonMain?.ChampionId,
                        MainChampionName = seasonMain?.ChampionName,
                        MainChampionGames = seasonMain?.Games,
                        MainChampionWins = seasonMain?.Wins,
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

        private static LoLSeasonSplitDto? Split(
            LoLSeason split,
            LoLRankedSeason? row,
            List<LoLRankSnapshot> snapshots,
            List<LoLRankedGameEntry> splitGames,
            DateTime now)
        {
            var current = split.StartsOn <= now && now <= split.EndsOn;
            var isOpgg = row?.Source == LoLRankedSeason.OpggSource;
            var isAdmin = row?.Source == LoLRankedSeason.AdminSource;

            var rowPeak = FromRow(row?.HighestTier, row?.HighestDivision, row?.HighestLp, row?.Source);
            var readPeak = snapshots.Count == 0 ? null : FromSnapshot(snapshots.MaxBy(Score)!);

            // On a tie, JungleDiff's own snapshot beats OP.GG; client and admin rows stay ahead of snapshots.
            var peak = isOpgg
                ? Highest(new[] { readPeak, rowPeak })
                : Highest(new[] { rowPeak, readPeak });

            LoLSeasonRankDto? end = null;
            if (!current)
            {
                var rowEnd = FromRow(row?.EndTier, row?.EndDivision, row?.EndLp, row?.Source);
                var snapEnd = snapshots.Count == 0 || split.EndsOn > now ? null : FromSnapshot(snapshots[^1]);

                // A JungleDiff snapshot captured strictly after an OP.GG import takes priority over that OP.GG end.
                end = isOpgg && snapEnd is not null && row is not null && snapshots[^1].CreatedOn > row.ReadOn
                    ? snapEnd
                    : rowEnd ?? snapEnd;
            }

            if (peak is null && end is null)
            {
                return null;
            }

            var snapRecord = RecordFromSnapshots(snapshots);
            var rowRecord = row is not null && (row.Wins is not null || row.Losses is not null)
                ? ((int Wins, int Losses)?)(row.Wins ?? 0, row.Losses ?? 0)
                : null;
            var record = PickRecord(snapRecord, rowRecord, isAdmin);

            var jgMain = MainChampionFromGames(splitGames);
            var rowMain = MainChampionFromRow(row);
            var expectedGames = record is { } r ? r.Wins + r.Losses : 0;
            var main = PickMainChampion(jgMain, rowMain, expectedGames, isAdmin);

            return new LoLSeasonSplitDto
            {
                SeasonId = split.Id,
                Name = LoLSeasonCatalog.SplitName(split),
                StartsOn = split.StartsOn,
                EndsOn = split.EndsOn,
                Current = current,
                Peak = peak,
                End = end,
                Wins = record?.Wins,
                Losses = record?.Losses,
                MainChampionId = main?.ChampionId,
                MainChampionName = main?.ChampionName,
                MainChampionGames = main?.Games,
                MainChampionWins = main?.Wins,
            };
        }

        private static (int Wins, int Losses)? RecordFromSnapshots(List<LoLRankSnapshot> snapshots)
        {
            if (snapshots.Count == 0)
            {
                return null;
            }

            var last = snapshots[^1];
            return last.Wins > 0 || last.Losses > 0 ? (last.Wins, last.Losses) : null;
        }

        private static (int Wins, int Losses)? PickRecord(
            (int Wins, int Losses)? snapRecord,
            (int Wins, int Losses)? rowRecord,
            bool rowIsAdmin)
        {
            if (rowIsAdmin && rowRecord is not null)
            {
                return rowRecord;
            }

            if (snapRecord is { } snap && rowRecord is { } row)
            {
                // Within a ranked season, W+L only grows: whoever holds more games is more recent, with JungleDiff
                // winning ties.
                return snap.Wins + snap.Losses >= row.Wins + row.Losses ? snap : row;
            }

            return snapRecord ?? rowRecord;
        }

        private static MainChampionCandidate? MainChampionFromGames(List<LoLRankedGameEntry> games)
        {
            if (games.Count == 0)
            {
                return null;
            }

            var top = games
                .GroupBy(x => x.ChampionId)
                .Select(g => new
                {
                    ChampionId = g.Key,
                    ChampionName = g.OrderByDescending(x => x.GameStart).First().ChampionName,
                    Games = g.Count(),
                    Wins = g.Count(x => x.Win),
                })
                .OrderByDescending(x => x.Games)
                .ThenByDescending(x => x.Wins)
                .ThenBy(x => x.ChampionId)
                .First();

            return new MainChampionCandidate(top.ChampionId, top.ChampionName, top.Games, top.Wins, games.Count);
        }

        private static MainChampionCandidate? MainChampionFromRow(LoLRankedSeason? row)
        {
            if (row is null || string.IsNullOrEmpty(row.MainChampionName))
            {
                return null;
            }

            return new MainChampionCandidate(
                row.MainChampionId,
                row.MainChampionName,
                row.MainChampionGames,
                row.MainChampionWins,
                TotalQueueGames: 0);
        }

        private static MainChampionCandidate? PickMainChampion(
            MainChampionCandidate? jgMain,
            MainChampionCandidate? rowMain,
            int expectedQueueGames,
            bool rowIsAdmin)
        {
            if (rowIsAdmin && rowMain is not null)
            {
                return rowMain;
            }

            if (jgMain is null)
            {
                return rowMain;
            }

            if (rowMain is null)
            {
                return jgMain;
            }

            // Prefer JungleDiff's exact per-queue champion count when it is at least as fresh as OP.GG, or when
            // JungleDiff tracks at least 90% of the queue's ranked games (OP.GG's most_champions mixes Solo + Flex).
            if ((jgMain.Games ?? 0) >= (rowMain.Games ?? 0))
            {
                return jgMain;
            }

            if (expectedQueueGames > 0 && jgMain.TotalQueueGames >= (int)Math.Ceiling(expectedQueueGames * FullCoverageThreshold))
            {
                return jgMain;
            }

            return rowMain;
        }

        private static List<LoLRankSnapshot> ForSplit(List<LoLRankSnapshot> snapshots, LoLSeason split, List<LoLSeason> orderedSeasons)
            => snapshots.Where(x => x.SeasonId is int id
                ? id == split.Id
                : LoLSeasonResolver.ResolveSeason(orderedSeasons, x.CreatedOn)?.Id == split.Id
                    || (x.CreatedOn >= split.StartsOn && x.CreatedOn <= split.EndsOn)).ToList();

        private static List<LoLRankSnapshot> ForSeason(List<LoLRankSnapshot> snapshots, HashSet<int> splitIds, DateTime startsOn, DateTime endsOn, List<LoLSeason> orderedSeasons)
            => snapshots.Where(x => x.SeasonId is int id
                ? splitIds.Contains(id)
                : (LoLSeasonResolver.ResolveSeason(orderedSeasons, x.CreatedOn) is { } resolved && splitIds.Contains(resolved.Id))
                    || (x.CreatedOn >= startsOn && x.CreatedOn <= endsOn)).ToList();

        private static long Score(LoLRankSnapshot snapshot)
            => LoLRankOrder.Score(LoLRankOrder.Tier(snapshot.Tier)!, snapshot.Rank, snapshot.LeaguePoints);

        private static long Score(LoLSeasonRankDto rank)
            => LoLRankOrder.Score(rank.Tier, rank.Division, rank.Lp);

        // The higher rank; on a tie the first given wins.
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

        private sealed record MainChampionCandidate(int? ChampionId, string ChampionName, int? Games, int? Wins, int TotalQueueGames);
    }
}
