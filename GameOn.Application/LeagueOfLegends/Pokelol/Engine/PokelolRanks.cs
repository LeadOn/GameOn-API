// <copyright file="PokelolRanks.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <summary>
    /// Ranks as absolute LP: Iron IV 0 LP is 0, each division is 100, Master 0 LP is 2800.
    /// </summary>
    public static class PokelolRanks
    {
        /// <summary>
        /// Index of the first apex tier (Master) in <see cref="Tiers"/>: no divisions from there.
        /// </summary>
        public const int ApexFrom = 7;

        /// <summary>
        /// The tiers, lowest first.
        /// </summary>
        public static readonly IReadOnlyList<string> Tiers = new[] { "IRON", "BRONZE", "SILVER", "GOLD", "PLATINUM", "EMERALD", "DIAMOND", "MASTER", "GRANDMASTER", "CHALLENGER" };

        /// <summary>
        /// The tiers' French names.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> TierFr = new Dictionary<string, string>
        {
            ["IRON"] = "Fer", ["BRONZE"] = "Bronze", ["SILVER"] = "Argent", ["GOLD"] = "Or", ["PLATINUM"] = "Platine",
            ["EMERALD"] = "Émeraude", ["DIAMOND"] = "Diamant", ["MASTER"] = "Master", ["GRANDMASTER"] = "Grandmaster", ["CHALLENGER"] = "Challenger",
        };

        private static readonly string[] Divisions = { "IV", "III", "II", "I" };

        /// <summary>
        /// Normalises a tier name, or null when it is not one.
        /// </summary>
        /// <param name="tier">Tier, any case.</param>
        /// <returns>The tier upper case, or null.</returns>
        public static string? NormTier(string? tier)
        {
            if (string.IsNullOrWhiteSpace(tier))
            {
                return null;
            }

            var upper = tier.Trim().ToUpperInvariant();
            return Array.IndexOf((string[])Tiers, upper) >= 0 ? upper : null;
        }

        /// <summary>
        /// Absolute LP of a rank.
        /// </summary>
        /// <param name="rank">Rank.</param>
        /// <returns>Absolute LP, or null without a rank.</returns>
        public static int? AbsLp(PokelolRank? rank)
        {
            var tier = NormTier(rank?.Tier);
            if (rank is null || tier is null)
            {
                return null;
            }

            var i = Array.IndexOf((string[])Tiers, tier);
            if (i >= ApexFrom)
            {
                return 2800 + rank.Lp;
            }

            var d = Array.IndexOf(Divisions, (rank.Division ?? "IV").ToUpperInvariant());
            return (i * 400) + (Math.Max(0, d) * 100) + rank.Lp;
        }

        /// <summary>
        /// Rank of an absolute LP value (Master and above all read as Master).
        /// </summary>
        /// <param name="abs">Absolute LP.</param>
        /// <returns>The rank.</returns>
        public static PokelolRank FromAbs(int abs)
        {
            var a = Math.Max(0, abs);
            if (a >= 2800)
            {
                return new PokelolRank { Tier = "MASTER", Division = "I", Lp = a - 2800 };
            }

            return new PokelolRank { Tier = Tiers[a / 400], Division = Divisions[(a % 400) / 100], Lp = a % 100 };
        }

        /// <summary>
        /// Virtual rank of normal games: like LP, with Grandmaster at 3200 and Challenger at 3600.
        /// </summary>
        /// <param name="abs">Virtual points.</param>
        /// <returns>The virtual rank.</returns>
        public static PokelolRank VirtualRank(int abs)
        {
            var a = Math.Max(0, abs);
            if (a >= 3600)
            {
                return new PokelolRank { Tier = "CHALLENGER", Division = "I", Lp = a - 2800 };
            }

            if (a >= 3200)
            {
                return new PokelolRank { Tier = "GRANDMASTER", Division = "I", Lp = a - 2800 };
            }

            return FromAbs(a);
        }

        /// <summary>
        /// Index of a tier, or -1.
        /// </summary>
        /// <param name="tier">Tier.</param>
        /// <returns>The index.</returns>
        public static int TierIndex(string? tier)
        {
            var t = NormTier(tier);
            return t is null ? -1 : Array.IndexOf((string[])Tiers, t);
        }

        /// <summary>
        /// French label of a rank (« Émeraude II »), without the LP.
        /// </summary>
        /// <param name="rank">Rank.</param>
        /// <returns>The label.</returns>
        public static string ShortLabel(PokelolRank? rank)
        {
            var t = NormTier(rank?.Tier);
            if (rank is null || t is null)
            {
                return "Non classé";
            }

            return TierIndex(t) >= ApexFrom ? TierFr[t] : $"{TierFr[t]} {rank.Division.ToUpperInvariant()}";
        }
    }
}
