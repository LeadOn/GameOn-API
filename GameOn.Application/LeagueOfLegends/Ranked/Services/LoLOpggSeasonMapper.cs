// <copyright file="LoLOpggSeasonMapper.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Services
{
    using GameOn.Application.Common.Services;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Domain;
    using GameOn.External.OpGg.Models;

    /// <summary>
    /// Maps OP.GG's historical season ranks, peaks, W/L records and main champion into <see cref="LoLRankedSeason"/>
    /// rows without ever overwriting admin edits, League client readings, or (by default) splits where JungleDiff
    /// already captured rank snapshots.
    /// </summary>
    public static class LoLOpggSeasonMapper
    {
        // OP.GG uses its own season IDs (skipping odd/preseason slots between 2018 and 2026). Each maps to the
        // last Riot LoLSeason split of that ranked season; when OP.GG includes a peak timestamp (high_rank_info),
        // the peak is placed on the exact split matching that timestamp inside the same ranked season.
        private static readonly IReadOnlyDictionary<int, int> OpggToRiotSeasonId = new Dictionary<int, int>
        {
            [1] = 1,    // S1 (2011)
            [2] = 2,    // S2 (2012)
            [3] = 3,    // S3 (2013)
            [4] = 4,    // S4 (2014)
            [5] = 5,    // S5 (2015)
            [6] = 6,    // S6 (2016)
            [7] = 7,    // S7 (2017)
            [11] = 8,   // S8 (2018)
            [13] = 9,   // S9 (2019)
            [15] = 10,  // S2020
            [17] = 11,  // S2021
            [19] = 12,  // S2022
            [21] = 13,  // S2023 S1
            [23] = 14,  // S2023 S2
            [25] = 15,  // S2024 S1
            [27] = 16,  // S2024 S2
            [29] = 17,  // S2024 S3
            [31] = 20,  // S2025 (last split)
            [33] = 23,  // S2026 (last split)
        };

        /// <summary>
        /// Maps an OP.GG queue name (<c>SOLORANKED</c>, <c>FLEXRANKED</c>) to league-v4's queue type.
        /// </summary>
        /// <param name="opggGameType">OP.GG game type.</param>
        /// <returns>The league-v4 queue type, or null for unsupported queues.</returns>
        public static string? MapQueueType(string? opggGameType)
            => opggGameType?.Trim().ToUpperInvariant() switch
            {
                "SOLORANKED" => LoLRankOrder.SoloQueue,
                "FLEXRANKED" => LoLRankOrder.FlexQueue,
                _ => null,
            };

        /// <summary>
        /// Converts an OP.GG numeric division (1–5) into a Roman numeral, using league-v4's « I » from Master up.
        /// Returns null when an older season (e.g. S3) has no division recorded.
        /// </summary>
        /// <param name="tier">Normalised Riot tier.</param>
        /// <param name="division">OP.GG division number.</param>
        /// <returns>The stored division string, or null.</returns>
        public static string? MapDivision(string tier, int? division)
        {
            if (LoLRankOrder.IsApex(tier))
            {
                return "I";
            }

            return division switch
            {
                1 => "I",
                2 => "II",
                3 => "III",
                4 => "IV",
                5 => "V",
                _ => null,
            };
        }

        /// <summary>
        /// Resolves Riot's <see cref="LoLSeason.Id"/> for an OP.GG season entry, using the static table for known
        /// OP.GG IDs and falling back on UTC timestamp resolution for future seasons.
        /// </summary>
        /// <param name="opggSeasonId">OP.GG's season ID.</param>
        /// <param name="recordedAtUtc">Optional UTC timestamp recorded by OP.GG.</param>
        /// <param name="preferExactSplitDate">When true (peaks), places the rank on the exact split containing <paramref name="recordedAtUtc"/> within the same ranked season.</param>
        /// <param name="isCurrentSeason">True when OP.GG flagged this as the running season.</param>
        /// <param name="seasons">Catalogue of Riot seasons.</param>
        /// <param name="nowUtc">Current UTC time.</param>
        /// <returns>The matching Riot <see cref="LoLSeason.Id"/>, or null when unmappable.</returns>
        public static int? ResolveRiotSeasonId(
            int opggSeasonId,
            DateTime? recordedAtUtc,
            bool preferExactSplitDate,
            bool isCurrentSeason,
            IReadOnlyList<LoLSeason> seasons,
            DateTime nowUtc)
        {
            var byId = seasons.ToDictionary(x => x.Id);

            if (OpggToRiotSeasonId.TryGetValue(opggSeasonId, out var mappedId) && byId.TryGetValue(mappedId, out var mappedSeason))
            {
                if (preferExactSplitDate && recordedAtUtc is DateTime peakAt)
                {
                    var dateSeason = LoLSeasonResolver.ResolveSeason(seasons, peakAt);
                    if (dateSeason is not null && string.Equals(dateSeason.RankedSeason, mappedSeason.RankedSeason, StringComparison.Ordinal))
                    {
                        return dateSeason.Id;
                    }
                }

                return mappedId;
            }

            if (recordedAtUtc is DateTime at)
            {
                var dateSeason = LoLSeasonResolver.ResolveSeason(seasons, at);
                if (dateSeason is not null)
                {
                    return dateSeason.Id;
                }
            }

            return isCurrentSeason ? LoLSeasonResolver.ResolveSeason(seasons, nowUtc)?.Id : null;
        }

        /// <summary>
        /// Merges an OP.GG profile into an account's <see cref="LoLRankedSeason"/> rows.
        /// </summary>
        /// <param name="existing">Tracked rows already in database.</param>
        /// <param name="playerId">Account ID.</param>
        /// <param name="profile">OP.GG summoner profile.</param>
        /// <param name="seasons">Known Riot seasons.</param>
        /// <param name="snapshotSplits">Splits (queue, seasonId) where JungleDiff already has rank history snapshots.</param>
        /// <param name="overwriteSnapshots">When false, OP.GG does not write End ranks on splits where JungleDiff already recorded snapshots.</param>
        /// <param name="nowUtc">Current UTC time.</param>
        /// <returns>New rows to add, and how many rows were added or updated.</returns>
        public static (List<LoLRankedSeason> Added, int Changed) Apply(
            IReadOnlyCollection<LoLRankedSeason> existing,
            int playerId,
            OpggSummonerProfile profile,
            IReadOnlyList<LoLSeason> seasons,
            IReadOnlySet<(string QueueType, int SeasonId)> snapshotSplits,
            bool overwriteSnapshots,
            DateTime nowUtc)
        {
            var added = new List<LoLRankedSeason>();
            var touched = new HashSet<(string QueueType, int SeasonId)>();

            foreach (var entry in profile.Seasons)
            {
                var queueType = MapQueueType(entry.GameType);
                if (queueType is null)
                {
                    continue;
                }

                var end = NormalizeRank(entry.EndRank);
                var peak = NormalizeRank(entry.PeakRank);

                if (!entry.IsCurrentSeason && end is not null)
                {
                    var endSeasonId = ResolveRiotSeasonId(entry.OpggSeasonId, entry.EndRank?.RecordedAtUtc, preferExactSplitDate: false, isCurrentSeason: false, seasons, nowUtc);
                    if (endSeasonId is int sid)
                    {
                        var allowEnd = overwriteSnapshots || !snapshotSplits.Contains((queueType, sid));
                        var writeEnd = allowEnd ? end : null;

                        // If peak belongs to the same split (or has no timestamp of its own), write both together.
                        var peakSeasonId = peak is null
                            ? null
                            : ResolveRiotSeasonId(entry.OpggSeasonId, entry.PeakRank?.RecordedAtUtc, preferExactSplitDate: true, isCurrentSeason: false, seasons, nowUtc);
                        var sameSplitPeak = peakSeasonId == sid ? peak : null;

                        if (Write(existing, added, playerId, queueType, sid, writeEnd, sameSplitPeak, entry.EndRank?.Wins, entry.EndRank?.Losses, null, nowUtc))
                        {
                            touched.Add((queueType, sid));
                        }

                        if (peak is not null && peakSeasonId is int psid && psid != sid)
                        {
                            if (Write(existing, added, playerId, queueType, psid, null, peak, null, null, null, nowUtc))
                            {
                                touched.Add((queueType, psid));
                            }
                        }

                        continue;
                    }
                }

                if (peak is not null)
                {
                    var peakSeasonId = ResolveRiotSeasonId(entry.OpggSeasonId, entry.PeakRank?.RecordedAtUtc, preferExactSplitDate: true, isCurrentSeason: entry.IsCurrentSeason, seasons, nowUtc);
                    if (peakSeasonId is int psid
                        && Write(existing, added, playerId, queueType, psid, null, peak, entry.PeakRank?.Wins, entry.PeakRank?.Losses, null, nowUtc))
                    {
                        touched.Add((queueType, psid));
                    }
                }
            }

            // Enrich the current ranked season with W/L per queue and the account's main champion.
            var currentRiotSeasonId = profile.CurrentOpggSeasonId is int opggCurrent
                ? ResolveRiotSeasonId(opggCurrent, null, preferExactSplitDate: false, isCurrentSeason: true, seasons, nowUtc)
                : LoLSeasonResolver.ResolveSeason(seasons, nowUtc)?.Id;

            if (currentRiotSeasonId is int curSid)
            {
                var currentRankedSeason = seasons.FirstOrDefault(x => x.Id == curSid)?.RankedSeason;
                var currentRankedSeasonIds = currentRankedSeason is null
                    ? new HashSet<int> { curSid }
                    : seasons.Where(x => x.RankedSeason == currentRankedSeason).Select(x => x.Id).ToHashSet();

                var main = profile.MostChampions.FirstOrDefault();
                var handledSolo = false;

                foreach (var (gameType, (wins, losses)) in profile.CurrentQueueRecords)
                {
                    var queueType = MapQueueType(gameType);
                    if (queueType is null)
                    {
                        continue;
                    }

                    var isSolo = queueType == LoLRankOrder.SoloQueue;
                    handledSolo |= isSolo;

                    var targetSid = EnrichCurrentSeason(
                        existing,
                        added,
                        playerId,
                        queueType,
                        curSid,
                        currentRankedSeasonIds,
                        snapshotSplits,
                        wins,
                        losses,
                        isSolo ? main : null,
                        nowUtc);

                    if (targetSid is int sid)
                    {
                        touched.Add((queueType, sid));
                    }
                }

                // If Solo/Duo had no league_stats record but has a current-season row/snapshot and most_champions,
                // still attach the main champion.
                if (main is not null && !handledSolo)
                {
                    var targetSid = EnrichCurrentSeason(
                        existing,
                        added,
                        playerId,
                        LoLRankOrder.SoloQueue,
                        curSid,
                        currentRankedSeasonIds,
                        snapshotSplits,
                        null,
                        null,
                        main,
                        nowUtc);

                    if (targetSid is int sid)
                    {
                        touched.Add((LoLRankOrder.SoloQueue, sid));
                    }
                }
            }

            return (added, touched.Count);
        }

        private static (string Tier, string? Division, int? Lp)? NormalizeRank(OpggRankInfo? info)
        {
            if (info is null)
            {
                return null;
            }

            var tier = LoLRankOrder.Tier(info.Tier);
            if (tier is null)
            {
                return null;
            }

            var division = MapDivision(tier, info.Division);
            var lp = info.Lp is >= 0 and <= 10000 ? info.Lp : null;
            return (tier, division, lp);
        }

        private static bool Write(
            IReadOnlyCollection<LoLRankedSeason> existing,
            List<LoLRankedSeason> added,
            int playerId,
            string queueType,
            int seasonId,
            (string Tier, string? Division, int? Lp)? end,
            (string Tier, string? Division, int? Lp)? peak,
            int? wins,
            int? losses,
            OpggChampionStat? main,
            DateTime nowUtc)
        {
            if (end is null && peak is null && wins is null && losses is null && main is null)
            {
                return false;
            }

            var row = existing.FirstOrDefault(x => x.QueueType == queueType && x.SeasonId == seasonId)
                ?? added.FirstOrDefault(x => x.QueueType == queueType && x.SeasonId == seasonId);

            if (row?.Source == LoLRankedSeason.AdminSource)
            {
                return false;
            }

            var isNew = row is null;
            if (isNew && end is null && peak is null)
            {
                return false;
            }

            row ??= new LoLRankedSeason
            {
                PlayerId = playerId,
                QueueType = queueType,
                SeasonId = seasonId,
                Source = LoLRankedSeason.OpggSource,
            };

            var isClient = !isNew && row.Source == LoLRankedSeason.ClientSource;
            var changed = isNew;

            if (end is { } e)
            {
                if (!isClient)
                {
                    if (row.EndTier != e.Tier || row.EndDivision != e.Division || row.EndLp != e.Lp)
                    {
                        row.EndTier = e.Tier;
                        row.EndDivision = e.Division;
                        row.EndLp = e.Lp;
                        changed = true;
                    }
                }
                else if (row.EndTier is null)
                {
                    row.EndTier = e.Tier;
                    row.EndDivision = e.Division;
                    row.EndLp = e.Lp;
                    changed = true;
                }
                else if (row.EndTier == e.Tier && row.EndDivision == e.Division && row.EndLp is null && e.Lp is not null)
                {
                    row.EndLp = e.Lp;
                    changed = true;
                }
            }

            if (peak is { } p)
            {
                if (!isClient)
                {
                    if (row.HighestTier != p.Tier || row.HighestDivision != p.Division || row.HighestLp != p.Lp)
                    {
                        row.HighestTier = p.Tier;
                        row.HighestDivision = p.Division;
                        row.HighestLp = p.Lp;
                        changed = true;
                    }
                }
                else if (row.HighestTier is null)
                {
                    row.HighestTier = p.Tier;
                    row.HighestDivision = p.Division;
                    row.HighestLp = p.Lp;
                    changed = true;
                }
                else if (row.HighestTier == p.Tier && row.HighestDivision == p.Division && row.HighestLp is null && p.Lp is not null)
                {
                    row.HighestLp = p.Lp;
                    changed = true;
                }
            }

            changed |= ApplyExtras(row, wins, losses, main, onlyIfMissing: isClient);

            if (!changed)
            {
                return false;
            }

            if (!isClient)
            {
                row.Source = LoLRankedSeason.OpggSource;
            }

            row.ReadOn = nowUtc;
            if (isNew)
            {
                added.Add(row);
            }

            return true;
        }

        private static int? EnrichCurrentSeason(
            IReadOnlyCollection<LoLRankedSeason> existing,
            List<LoLRankedSeason> added,
            int playerId,
            string queueType,
            int curSid,
            HashSet<int> currentRankedSeasonIds,
            IReadOnlySet<(string QueueType, int SeasonId)> snapshotSplits,
            int? wins,
            int? losses,
            OpggChampionStat? main,
            DateTime nowUtc)
        {
            var row = existing.FirstOrDefault(x => x.QueueType == queueType && x.SeasonId == curSid)
                ?? added.FirstOrDefault(x => x.QueueType == queueType && x.SeasonId == curSid);

            if (row is not null)
            {
                if (row.Source == LoLRankedSeason.AdminSource || !ApplyExtras(row, wins, losses, main, onlyIfMissing: false))
                {
                    return null;
                }

                row.ReadOn = nowUtc;
                return row.SeasonId;
            }

            // If JungleDiff already has rank snapshots on the running split, attach W/L and main champion to it:
            // LoLSeasonSummaryBuilder renders the split from those snapshots and merges the row's extras onto it.
            if (snapshotSplits.Contains((queueType, curSid)))
            {
                var created = new LoLRankedSeason
                {
                    PlayerId = playerId,
                    QueueType = queueType,
                    SeasonId = curSid,
                    Source = LoLRankedSeason.OpggSource,
                    ReadOn = nowUtc,
                };

                if (!ApplyExtras(created, wins, losses, main, onlyIfMissing: false))
                {
                    return null;
                }

                added.Add(created);
                return curSid;
            }

            // Otherwise, fall back to the latest split row already stored in the same ranked season (e.g. a peak
            // recorded during an earlier split of the running year). Never create a rankless stub on an empty split.
            var fallback = existing.Concat(added)
                .Where(x => x.QueueType == queueType && currentRankedSeasonIds.Contains(x.SeasonId))
                .OrderByDescending(x => x.SeasonId)
                .FirstOrDefault();

            if (fallback is null || fallback.Source == LoLRankedSeason.AdminSource || !ApplyExtras(fallback, wins, losses, main, onlyIfMissing: false))
            {
                return null;
            }

            fallback.ReadOn = nowUtc;
            return fallback.SeasonId;
        }

        private static bool ApplyExtras(LoLRankedSeason row, int? wins, int? losses, OpggChampionStat? main, bool onlyIfMissing)
        {
            var changed = false;

            if (wins is >= 0 && (!onlyIfMissing || row.Wins is null) && row.Wins != wins)
            {
                row.Wins = wins;
                changed = true;
            }

            if (losses is >= 0 && (!onlyIfMissing || row.Losses is null) && row.Losses != losses)
            {
                row.Losses = losses;
                changed = true;
            }

            if (main is not null && (!onlyIfMissing || row.MainChampionName is null))
            {
                var clippedName = TextBounds.Clip(main.ChampionName, LoLRankedSeason.MainChampionNameMaxLength);
                if (row.MainChampionId != main.ChampionId
                    || row.MainChampionName != clippedName
                    || row.MainChampionGames != main.Games
                    || row.MainChampionWins != main.Wins)
                {
                    row.MainChampionId = main.ChampionId;
                    row.MainChampionName = clippedName;
                    row.MainChampionGames = main.Games;
                    row.MainChampionWins = main.Wins;
                    changed = true;
                }
            }

            return changed;
        }
    }
}
