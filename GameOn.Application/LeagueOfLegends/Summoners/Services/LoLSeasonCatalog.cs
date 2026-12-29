// <copyright file="LoLSeasonCatalog.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Services
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Domain;

    /// <summary>
    /// Names Riot's seasons, and files a season the League client announces among the ranked seasons.
    /// </summary>
    public static class LoLSeasonCatalog
    {
        /// <summary>
        /// A split's name: « 2026 · Split 3 », or the season's own name before 2023 (one season a year).
        /// </summary>
        /// <param name="season">The season.</param>
        /// <returns>The name.</returns>
        public static string SplitName(LoLSeason season)
            => season.Split is null ? season.RankedSeason : $"{season.Year} · Split {season.Split}";

        /// <summary>
        /// Builds a season the client announces and the catalogue lacks. A first split opens a ranked season
        /// of its own (« S2027 »); a later one joins the ranked season of the split before it, as in 2025 and
        /// 2026 where the ranks were reset once a year. An admin corrects it if Riot resets at a split again.
        /// </summary>
        /// <param name="client">The season the client announces.</param>
        /// <param name="known">The seasons already in the catalogue.</param>
        /// <returns>The new season.</returns>
        public static LoLSeason FromClient(LoLClientSeasonDto client, IEnumerable<LoLSeason> known)
        {
            var startsOn = LoLSeasonResolver.ToUtc(client.StartsOn);
            var endsOn = LoLSeasonResolver.ToUtc(client.EndsOn);

            // A season starting in the first days of January belongs to that year: read on the date alone.
            var year = startsOn.Year;
            var before = known.Where(x => x.Id < client.Id).OrderByDescending(x => x.Id).FirstOrDefault();
            var rankedSeason = client.Split is > 1 && before is not null && before.Year == year
                ? before.RankedSeason
                : $"S{year}";

            return new LoLSeason
            {
                Id = client.Id,
                StartsOn = startsOn,
                EndsOn = endsOn,
                Year = year,
                Split = client.Split is > 0 ? client.Split : null,
                RankedSeason = rankedSeason,
            };
        }
    }
}
