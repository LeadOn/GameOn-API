// <copyright file="LoLSeasonResolver.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Services
{
    using GameOn.Domain;

    /// <summary>
    /// Maps timestamps and rank snapshots to Riot's <see cref="LoLSeason"/> splits and their ranked seasons
    /// (the periods between two rank resets, named by <see cref="LoLSeason.RankedSeason"/>).
    /// </summary>
    public static class LoLSeasonResolver
    {
        /// <summary>
        /// Normalises a timestamp to UTC. An unspecified kind is treated as already UTC (Riot and our DB store UTC).
        /// </summary>
        /// <param name="value">Timestamp.</param>
        /// <returns>UTC timestamp.</returns>
        public static DateTime ToUtc(DateTime value)
            => value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
                : value.ToUniversalTime();

        /// <summary>
        /// Resolves the split a UTC timestamp falls into: the latest season whose <see cref="LoLSeason.StartsOn"/> is
        /// at or before <paramref name="timestampUtc"/>. Timestamps in the 12-hour off-season gap after a split ends
        /// still belong to that ending split until the next one opens.
        /// </summary>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="timestampUtc">Timestamp (UTC).</param>
        /// <returns>The matching season, or null when the timestamp predates every known season.</returns>
        public static LoLSeason? ResolveSeason(IReadOnlyList<LoLSeason> seasons, DateTime timestampUtc)
        {
            var utc = ToUtc(timestampUtc);
            LoLSeason? match = null;

            foreach (var season in seasons)
            {
                if (season.StartsOn <= utc
                    && (match is null || season.StartsOn > match.StartsOn || (season.StartsOn == match.StartsOn && season.Id > match.Id)))
                {
                    match = season;
                }
            }

            return match;
        }

        /// <summary>
        /// Resolves the split a fresh <c>league-v4</c> snapshot belongs to. Normally the latest started split; if Riot
        /// resets slightly ahead of the scheduled <see cref="LoLSeason.StartsOn"/> during the off-season window after
        /// the previous split ended and win/loss counters dropped, the snapshot is stamped with the upcoming ranked
        /// season instead.
        /// </summary>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="nowUtc">Current time (UTC).</param>
        /// <param name="lastEntry">Previous snapshot in the same queue, if any.</param>
        /// <param name="entryWins">Win counter reported by league-v4.</param>
        /// <param name="entryLosses">Loss counter reported by league-v4.</param>
        /// <returns>The resolved season, or null when the catalogue is empty.</returns>
        public static LoLSeason? ResolveForSnapshot(
            IReadOnlyList<LoLSeason> seasons,
            DateTime nowUtc,
            LeagueOfLegendsRankHistory? lastEntry,
            int entryWins,
            int entryLosses)
        {
            var utc = ToUtc(nowUtc);
            var current = ResolveSeason(seasons, utc);

            if (current is not null
                && utc > current.EndsOn
                && lastEntry is not null
                && (entryWins < lastEntry.Wins || entryLosses < lastEntry.Losses))
            {
                var next = seasons
                    .Where(x => x.StartsOn > utc)
                    .OrderBy(x => x.StartsOn)
                    .ThenBy(x => x.Id)
                    .FirstOrDefault();

                if (next is not null && !string.Equals(next.RankedSeason, current.RankedSeason, StringComparison.Ordinal))
                {
                    return next;
                }
            }

            return current;
        }

        /// <summary>
        /// Returns the ranked season active at <paramref name="nowUtc"/> (switching at the new season's
        /// <see cref="LoLSeason.StartsOn"/>, so ranks stay visible during the off-season gap before launch).
        /// </summary>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="nowUtc">Current time (UTC).</param>
        /// <returns>The active ranked season name, or null when the catalogue has none started yet.</returns>
        public static string? CurrentRankedSeason(IReadOnlyList<LoLSeason> seasons, DateTime nowUtc)
            => ResolveSeason(seasons, nowUtc)?.RankedSeason;

        /// <summary>
        /// Returns the ranked season a snapshot belongs to, preferring its stored <paramref name="seasonId"/> and
        /// falling back to date resolution when null.
        /// </summary>
        /// <param name="byId">Known seasons keyed by ID.</param>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="seasonId">Stored season ID, when known.</param>
        /// <param name="createdOnUtc">Snapshot timestamp (UTC).</param>
        /// <returns>The ranked season name, or null when unknown.</returns>
        public static string? RankedSeasonOf(
            IReadOnlyDictionary<int, LoLSeason> byId,
            IReadOnlyList<LoLSeason> seasons,
            int? seasonId,
            DateTime createdOnUtc)
        {
            if (seasonId is int id && byId.TryGetValue(id, out var season))
            {
                return season.RankedSeason;
            }

            return ResolveSeason(seasons, createdOnUtc)?.RankedSeason;
        }

        /// <summary>
        /// Returns every split ID belonging to a given ranked season.
        /// </summary>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="rankedSeason">Ranked season name (e.g. « S2026 »).</param>
        /// <returns>Matching split IDs.</returns>
        public static HashSet<int> SeasonIdsOfRankedSeason(IReadOnlyList<LoLSeason> seasons, string? rankedSeason)
        {
            if (string.IsNullOrWhiteSpace(rankedSeason))
            {
                return new HashSet<int>();
            }

            var target = rankedSeason.Trim();
            return seasons
                .Where(x => string.Equals(x.RankedSeason, target, StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Id)
                .ToHashSet();
        }

        /// <summary>
        /// Whether two chronological snapshots in the same queue belong to the same ranked season (no rank reset
        /// between them). A drop in wins or losses always marks a reset, even outside catalogued dates.
        /// </summary>
        /// <param name="byId">Known seasons keyed by ID.</param>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="before">Earlier snapshot.</param>
        /// <param name="after">Later snapshot.</param>
        /// <returns>True when both snapshots can be compared on the same LP ladder.</returns>
        public static bool SameRankedSeason(
            IReadOnlyDictionary<int, LoLSeason> byId,
            IReadOnlyList<LoLSeason> seasons,
            (int? SeasonId, DateTime CreatedOn, int Wins, int Losses) before,
            (int? SeasonId, DateTime CreatedOn, int Wins, int Losses) after)
        {
            if (after.Wins < before.Wins || after.Losses < before.Losses)
            {
                return false;
            }

            if (seasons.Count == 0)
            {
                return true;
            }

            var beforeSeason = RankedSeasonOf(byId, seasons, before.SeasonId, before.CreatedOn);
            var afterSeason = RankedSeasonOf(byId, seasons, after.SeasonId, after.CreatedOn);

            return string.Equals(beforeSeason, afterSeason, StringComparison.Ordinal);
        }

        /// <summary>
        /// Picks a player's current rank in one queue: the newest snapshot in the active ranked season, or null once
        /// a new ranked season has started and the player has not been placed yet.
        /// </summary>
        /// <param name="historyDescending">The queue's snapshots, newest first.</param>
        /// <param name="seasons">Known seasons.</param>
        /// <param name="nowUtc">Current time (UTC).</param>
        /// <returns>The current rank snapshot, or null when unranked in the active ranked season.</returns>
        public static LeagueOfLegendsRankHistory? LatestInCurrentRankedSeason(
            IReadOnlyList<LeagueOfLegendsRankHistory> historyDescending,
            IReadOnlyList<LoLSeason> seasons,
            DateTime nowUtc)
        {
            if (historyDescending.Count == 0)
            {
                return null;
            }

            if (seasons.Count == 0)
            {
                return historyDescending.FirstOrDefault(x => LoLRankOrder.Tier(x.Tier) is not null);
            }

            var utc = ToUtc(nowUtc);
            var byId = seasons.ToDictionary(x => x.Id);

            // If an early-reset snapshot was already stamped for the upcoming season before its scheduled StartsOn,
            // treat that season as active for this queue so the newly placed rank shows immediately.
            string? activeRankedSeason = null;
            if (historyDescending[0].SeasonId is int latestId
                && byId.TryGetValue(latestId, out var latestSeason)
                && latestSeason.StartsOn > utc)
            {
                activeRankedSeason = latestSeason.RankedSeason;
            }
            else
            {
                activeRankedSeason = CurrentRankedSeason(seasons, utc);
            }

            if (activeRankedSeason is null)
            {
                return null;
            }

            return historyDescending.FirstOrDefault(x =>
                LoLRankOrder.Tier(x.Tier) is not null
                && string.Equals(RankedSeasonOf(byId, seasons, x.SeasonId, x.CreatedOn), activeRankedSeason, StringComparison.Ordinal));
        }
    }
}
