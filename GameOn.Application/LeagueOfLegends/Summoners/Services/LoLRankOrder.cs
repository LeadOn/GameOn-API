// <copyright file="LoLRankOrder.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Services
{
    /// <summary>
    /// Reads and orders ranks as Riot writes them, whatever the source (league-v4, the League client, OP.GG):
    /// tiers and divisions are passed through a whitelist, and two ranks compare tier first, then division,
    /// then LP. Unlike <see cref="LoLRankScaleCalculator"/>, Master, Grandmaster and Challenger stay apart.
    /// </summary>
    public static class LoLRankOrder
    {
        /// <summary>
        /// Solo/Duo's queue type.
        /// </summary>
        public const string SoloQueue = "RANKED_SOLO_5x5";

        /// <summary>
        /// Flex's queue type.
        /// </summary>
        public const string FlexQueue = "RANKED_FLEX_SR";

        /// <summary>
        /// The ranked queues, Solo/Duo first.
        /// </summary>
        public static readonly IReadOnlyList<string> RankedQueues = new[] { SoloQueue, FlexQueue };

        /// <summary>
        /// The tiers, lowest first.
        /// </summary>
        public static readonly IReadOnlyList<string> Tiers = new[]
        {
            "IRON", "BRONZE", "SILVER", "GOLD", "PLATINUM", "EMERALD", "DIAMOND", "MASTER", "GRANDMASTER", "CHALLENGER",
        };

        private static readonly IReadOnlyList<string> Divisions = new[] { "IV", "III", "II", "I" };

        private static readonly int MasterIndex = 7;

        /// <summary>
        /// Reads a tier: one of <see cref="Tiers"/>, whatever its case, else null (empty, NONE, UNRANKED, anything else).
        /// </summary>
        /// <param name="raw">The tier as a source wrote it.</param>
        /// <returns>The tier in capitals, or null.</returns>
        public static string? Tier(string? raw)
        {
            var tier = raw?.Trim().ToUpperInvariant();
            return tier is not null && Tiers.Contains(tier) ? tier : null;
        }

        /// <summary>
        /// Gets a value indicating whether a source may send this as a tier: a tier, or a word for none.
        /// </summary>
        /// <param name="raw">The tier as a source wrote it.</param>
        /// <returns>True when readable.</returns>
        public static bool IsReadableTier(string? raw)
        {
            var tier = raw?.Trim().ToUpperInvariant() ?? string.Empty;
            return tier is "" or "NONE" or "UNRANKED" || Tiers.Contains(tier);
        }

        /// <summary>
        /// Gets a value indicating whether a source may send this as a division: I to IV, or a word for none.
        /// </summary>
        /// <param name="raw">The division as a source wrote it.</param>
        /// <returns>True when readable.</returns>
        public static bool IsReadableDivision(string? raw)
        {
            var division = raw?.Trim().ToUpperInvariant() ?? string.Empty;
            return division is "" or "NA" or "NONE" || Divisions.Contains(division);
        }

        /// <summary>
        /// Gets a value indicating whether a tier has no division (Master and above).
        /// </summary>
        /// <param name="tier">A tier read by <see cref="Tier"/>.</param>
        /// <returns>True from Master up.</returns>
        public static bool IsApex(string tier) => IndexOf(Tiers, tier) >= MasterIndex;

        /// <summary>
        /// Reads the division of a rank, stored league-v4's way: « I » from Master up (the client says « NA »).
        /// </summary>
        /// <param name="tier">A tier read by <see cref="Tier"/>.</param>
        /// <param name="raw">The division as a source wrote it.</param>
        /// <returns>The division, or null when a tier below Master has none readable.</returns>
        public static string? Division(string tier, string? raw)
        {
            if (IsApex(tier))
            {
                return "I";
            }

            var division = raw?.Trim().ToUpperInvariant();
            return division is not null && Divisions.Contains(division) ? division : null;
        }

        /// <summary>
        /// The division to show: none from Master up.
        /// </summary>
        /// <param name="tier">A tier read by <see cref="Tier"/>.</param>
        /// <param name="division">The stored division.</param>
        /// <returns>The division, or null.</returns>
        public static string? Shown(string tier, string? division) => IsApex(tier) ? null : division;

        /// <summary>
        /// Places a rank on one scale, to compare two: tier, then division, then LP (0 when unknown).
        /// </summary>
        /// <param name="tier">A tier read by <see cref="Tier"/>.</param>
        /// <param name="division">The division (ignored from Master up).</param>
        /// <param name="lp">The LP, when known.</param>
        /// <returns>The higher the better.</returns>
        public static long Score(string tier, string? division, int? lp)
        {
            var divisionIndex = IsApex(tier) ? 0 : Math.Max(0, IndexOf(Divisions, division ?? string.Empty));
            return (IndexOf(Tiers, tier) * 1_000_000L) + (divisionIndex * 10_000L) + Math.Max(0, lp ?? 0);
        }

        private static int IndexOf(IReadOnlyList<string> list, string value)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] == value)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
