// <copyright file="PokelolArchetypes.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameOn.External.DataDragon.Models;

    /// <summary>
    /// Build archetypes, read from a game's items or drawn for a champion, and finished items.
    /// </summary>
    public static class PokelolArchetypes
    {
        /// <summary>
        /// The archetypes a build can be imposed as.
        /// </summary>
        public static readonly IReadOnlyList<string> All = new[] { "Support", "AP", "Critique", "Létalité", "On-hit", "Bruiser", "Tank" };

        // Support quest items, in case Data Dragon's tags miss them.
        // Items that transform in game: Data Dragon does not link them to their starting form.
        private static readonly Dictionary<int, int> Transforms = new Dictionary<int, int> { [3042] = 3004, [3040] = 3003, [3121] = 3119 };

        private static readonly HashSet<int> SupportItems = new HashSet<int> { 3865, 3866, 3867, 3869, 3870, 3871, 3876, 3877 };

        private static readonly Dictionary<string, string> Family = new Dictionary<string, string>
        {
            ["AP"] = "AP", ["Critique"] = "AD", ["Létalité"] = "AD", ["On-hit"] = "AD", ["AD"] = "AD", ["Bruiser"] = "BR", ["Tank"] = "TK", ["Support"] = "SP",
        };

        /// <summary>
        /// Whether an item respects a build: one of its items, a component of one, or its upgrade (Muramana,
        /// Seraph's, tier-3 boots…).
        /// </summary>
        /// <param name="id">Item ID.</param>
        /// <param name="allowed">Items of the build.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>True when it respects the build.</returns>
        public static bool InBuildTree(int id, IReadOnlySet<int> allowed, DataDragonCatalog catalog)
        {
            if (allowed.Contains(id) || ComponentsOf(id, catalog).Overlaps(allowed))
            {
                return true;
            }

            return allowed.Any(a => ComponentsOf(a, catalog).Contains(id));
        }

        /// <summary>
        /// Whether an item is finished (checked by the imposed build): neither a consumable, a trinket nor a component.
        /// </summary>
        /// <param name="id">Item ID.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>True for a finished item.</returns>
        public static bool IsFinishedItem(int id, DataDragonCatalog catalog)
        {
            var d = catalog.Item(id);
            if (d is null)
            {
                return false;
            }

            var tags = d.Tags;
            if (d.Consumed || tags.Contains("Consumable") || tags.Contains("Trinket") || (tags.Contains("Vision") && d.Gold < 300))
            {
                return false;
            }

            if (tags.Contains("Boots"))
            {
                return d.Depth >= 2;
            }

            return d.Into == 0 && d.Gold >= 900;
        }

        /// <summary>
        /// The distinct finished items of a list, in order.
        /// </summary>
        /// <param name="ids">Item IDs.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>The finished ones.</returns>
        public static List<int> FinishedOf(IEnumerable<int> ids, DataDragonCatalog catalog)
            => ids.Where(x => x > 0).Distinct().Where(x => IsFinishedItem(x, catalog)).ToList();

        /// <summary>
        /// The archetype a list of items reads as.
        /// </summary>
        /// <param name="itemIds">Item IDs.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>The archetype, or null when nothing tells.</returns>
        public static string? ClassifyItems(IEnumerable<int> itemIds, DataDragonCatalog catalog)
            => Classify(itemIds, catalog);

        /// <summary>
        /// The archetype a game reads as, with leniency: until the player is full items (six finished ones), a
        /// support item does not count — a game ended early where they had to go support does not betray them.
        /// </summary>
        /// <param name="itemIds">Items of the game.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>The archetype, or null.</returns>
        public static string? FairLabel(IReadOnlyCollection<int> itemIds, DataDragonCatalog catalog)
        {
            var full = FinishedOf(itemIds, catalog).Count >= 6;
            return Classify(full ? itemIds : itemIds.Where(id => !SupportItems.Contains(id) && !(catalog.Item(id)?.Tags.Contains("GoldPer") ?? false)), catalog);
        }

        /// <summary>
        /// A coherent archetype for a champion without items (starter, wheel, egg), from Riot's classes.
        /// </summary>
        /// <param name="champion">Champion.</param>
        /// <param name="rng">Random source in [0, 1).</param>
        /// <returns>The archetype.</returns>
        public static string ChampionBuild(DataDragonChampion champion, Func<double> rng)
        {
            var magic = champion.Magic > champion.Attack;
            return champion.Tags.FirstOrDefault() switch
            {
                "Support" => "Support",
                "Mage" => "AP",
                "Marksman" => magic ? "AP" : (rng() < 0.8 ? "Critique" : "On-hit"),
                "Assassin" => magic ? "AP" : "Létalité",
                "Fighter" => magic ? "AP" : (rng() < 0.65 ? "Bruiser" : "Létalité"),
                "Tank" => magic && champion.Tags.Contains("Mage") ? "AP" : "Tank",
                _ => magic ? "AP" : "AD",
            };
        }

        /// <summary>
        /// Whether the archetype played respects the one imposed.
        /// </summary>
        /// <param name="expected">Archetype imposed.</param>
        /// <param name="actual">Archetype played.</param>
        /// <returns>True when respected, false when not, null when it cannot tell.</returns>
        public static bool? BuildOk(string? expected, string? actual)
        {
            if (expected is null || actual is null)
            {
                return null;
            }

            if (expected == actual)
            {
                return true;
            }

            if (actual == "AD" && Family.TryGetValue(expected, out var family) && family == "AD")
            {
                return true;
            }

            return expected == "Bruiser" && actual == "AD";
        }

        private static string? Classify(IEnumerable<int> itemIds, DataDragonCatalog catalog)
        {
            int support = 0, ap = 0, ad = 0, crit = 0, leth = 0, attackSpeed = 0, onHit = 0, tank = 0, hp = 0, counted = 0;

            foreach (var id in itemIds.Where(x => x > 0))
            {
                if (SupportItems.Contains(id))
                {
                    support++;
                    continue;
                }

                var it = catalog.Item(id);
                if (it is null)
                {
                    continue;
                }

                var tags = it.Tags;
                if (tags.Contains("GoldPer"))
                {
                    support++;
                    continue;
                }

                if (tags.Contains("Boots") || tags.Contains("Consumable") || tags.Contains("Trinket") || it.Gold < 1100)
                {
                    continue;
                }

                counted++;
                double Stat(string name) => it.Stats.TryGetValue(name, out var v) ? v : 0;
                var isAp = tags.Contains("SpellDamage") || Stat("FlatMagicDamageMod") > 0;
                var isAd = tags.Contains("Damage") || Stat("FlatPhysicalDamageMod") > 0;
                var isCrit = tags.Contains("CriticalStrike") || Stat("FlatCritChanceMod") > 0;
                var isAs = tags.Contains("AttackSpeed") || Stat("PercentAttackSpeedMod") > 0;
                var isDef = tags.Contains("Armor") || tags.Contains("SpellBlock") || Stat("FlatArmorMod") > 0 || Stat("FlatSpellBlockMod") > 0;
                var isHp = tags.Contains("Health") || Stat("FlatHPPoolMod") > 0;

                if (isAp)
                {
                    ap++;
                }

                if (isAd)
                {
                    ad++;
                }

                if (isCrit)
                {
                    crit++;
                }

                if (isAd && tags.Contains("ArmorPenetration") && !isCrit)
                {
                    leth++;
                }

                if (isAs && !isCrit)
                {
                    attackSpeed++;
                }

                if (tags.Contains("OnHit") && !isCrit)
                {
                    onHit++;
                }

                if ((isDef || isHp) && !isAd && !isAp)
                {
                    tank++;
                }

                if (isHp)
                {
                    hp++;
                }
            }

            if (support > 0)
            {
                return "Support";
            }

            if (counted == 0)
            {
                return null;
            }

            if (ap >= 2 && ap >= ad)
            {
                return "AP";
            }

            if (crit >= 2)
            {
                return "Critique";
            }

            if (leth >= 2)
            {
                return "Létalité";
            }

            if (onHit >= 1 && onHit + attackSpeed >= 3)
            {
                return "On-hit";
            }

            if (tank >= 2 && ad + ap <= 1)
            {
                return "Tank";
            }

            if (ad >= 1 && hp >= 1)
            {
                return "Bruiser";
            }

            if (ap >= 1 && ap >= ad)
            {
                return "AP";
            }

            if (leth >= 1)
            {
                return "Létalité";
            }

            if (crit >= 1)
            {
                return "Critique";
            }

            if (tank >= 1)
            {
                return "Tank";
            }

            return ad >= 1 ? "AD" : null;
        }

        // Every component of an item, at any depth (and the starting form of a transformed item).
        private static HashSet<int> ComponentsOf(int id, DataDragonCatalog catalog)
        {
            var seen = new HashSet<int>();
            var stack = new Stack<int>();
            stack.Push(id);
            while (stack.Count > 0)
            {
                var current = stack.Pop();
                var parents = (catalog.Item(current)?.From ?? new List<int>()).ToList();
                if (Transforms.TryGetValue(current, out var start))
                {
                    parents.Add(start);
                }

                foreach (var parent in parents.Where(seen.Add))
                {
                    stack.Push(parent);
                }
            }

            return seen;
        }
    }
}
