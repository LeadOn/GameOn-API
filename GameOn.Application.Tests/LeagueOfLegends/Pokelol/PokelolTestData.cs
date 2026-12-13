// <copyright file="PokelolTestData.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.External.DataDragon.Models;
    using GameOn.External.OpGg.Models;

    /// <summary>
    /// A small Data Dragon catalog and OP.GG pages shaped like the real ones (Annie, Janna).
    /// </summary>
    internal static class PokelolTestData
    {
        /// <summary>
        /// Annie's champion key.
        /// </summary>
        public const string Annie = "1";

        /// <summary>
        /// Gets a catalog holding the items the tests use.
        /// </summary>
        public static DataDragonCatalog Catalog { get; } = BuildCatalog();

        /// <summary>
        /// Annie as OP.GG shows her: mostly mid, about one game in ten support (with AP items and the support quest
        /// item bought late), a little top, a few ADC and jungle games that do not count.
        /// </summary>
        /// <returns>The positions.</returns>
        public static List<OpggPositionBuilds> AnniePositions() => new List<OpggPositionBuilds>
        {
            AnnieAt("MID", 28200, withQuestItem: false),
            AnnieAt("SUPPORT", 3600, withQuestItem: true),
            AnnieAt("TOP", 2000, withQuestItem: false),
            AnnieAt("ADC", 700, withQuestItem: false),
            AnnieAt("JUNGLE", 24, withQuestItem: false),
        };

        /// <summary>
        /// Annie's mid page alone.
        /// </summary>
        /// <returns>The position.</returns>
        public static OpggPositionBuilds AnnieMid() => AnnieAt("MID", 28200, withQuestItem: false);

        /// <summary>
        /// Annie's support page alone.
        /// </summary>
        /// <returns>The position.</returns>
        public static OpggPositionBuilds AnnieSupport() => AnnieAt("SUPPORT", 3600, withQuestItem: true);

        /// <summary>
        /// Creates an OP.GG item group.
        /// </summary>
        /// <param name="pickRate">Pick rate.</param>
        /// <param name="ids">Item IDs.</param>
        /// <returns>The group.</returns>
        public static OpggItemPick Pick(double pickRate, params int[] ids) => new OpggItemPick { Ids = ids.ToList(), PickRate = pickRate };

        /// <summary>
        /// Creates an OP.GG rune page.
        /// </summary>
        /// <param name="keystone">Keystone.</param>
        /// <param name="primary">Primary tree.</param>
        /// <param name="pickRate">Pick rate.</param>
        /// <returns>The page.</returns>
        public static OpggRunePage Page(int keystone, int primary, double pickRate) => new OpggRunePage
        {
            Keystone = keystone,
            PrimaryStyle = primary,
            SubStyle = 8200,
            Perks = new List<int> { keystone, 8226, 8210, 8237, 8345, 8347 },
            Shards = new List<int> { 5008, 5008, 5001 },
            PickRate = pickRate,
        };

        private static OpggPositionBuilds AnnieAt(string position, long games, bool withQuestItem) => new OpggPositionBuilds
        {
            Position = position,
            Games = games,
            Cores = new List<OpggItemPick>
            {
                Pick(0.09, 3118, 4646, 4645),
                Pick(0.04, 3118, 3116, 6653),
                Pick(0.03, 3118, 4646, 3089),

                // Same items as the first path, another order: not another build.
                Pick(0.02, 4646, 3118, 4645),
                Pick(0.01, 3118, 3157, 3152),
            },
            Boots = new List<OpggItemPick> { Pick(0.53, 3020), Pick(0.38, 3158), Pick(0.07, 3009) },
            LastItems = (withQuestItem ? new List<OpggItemPick> { Pick(0.78, 3871) } : new List<OpggItemPick>())
                .Concat(new[] { Pick(0.74, 3118), Pick(0.30, 3116), Pick(0.29, 4646), Pick(0.16, 3152), Pick(0.13, 1082), Pick(0.13, 6653), Pick(0.11, 3157), Pick(0.10, 3089) })
                .ToList(),
            RunePages = new List<OpggRunePage>
            {
                Page(8112, 8100, 0.47),
                Page(8214, 8200, 0.12),
                Page(8128, 8100, 0.09),

                // Electrocute again with another secondary tree: not another keystone.
                Page(8112, 8100, 0.05),
                Page(8229, 8200, 0.02),
            },
        };

        private static DataDragonCatalog BuildCatalog()
        {
            var items = new List<DataDragonItem>
            {
                // Mage items.
                Ap(3118, "Malignance"),
                Ap(4646, "Stormsurge", "GoldPer"),
                Ap(4645, "Shadowflame"),
                Ap(3116, "Rylai's Crystal Scepter", "Health"),
                Ap(6653, "Liandry's Torment", "Health"),
                Ap(3089, "Rabadon's Deathcap"),
                Ap(3157, "Zhonya's Hourglass", "Armor"),
                Ap(3152, "Hextech Rocketbelt", "Health"),

                // Enchanter and tank support items.
                Ap(6617, "Moonstone Renewer", "Health", "ManaRegen"),
                Ap(3107, "Redemption", "ManaRegen"),
                Ap(2065, "Shurelya's Battlesong", "ManaRegen"),
                Ap(3504, "Ardent Censer", "AttackSpeed", "ManaRegen"),
                Item(3222, "Mikael's Blessing", 2300, "Health", "ManaRegen"),
                Item(3190, "Locket of the Iron Solari", 2200, "Health", "Armor", "SpellBlock"),
                Item(3109, "Knight's Vow", 2300, "Health", "Armor"),
                Item(3050, "Zeke's Convergence", 2200, "Health", "Armor", "SpellBlock"),
                Item(3075, "Thornmail", 2450, "Health", "Armor"),
                Item(3068, "Sunfire Aegis", 2700, "Health", "Armor"),
                Item(3143, "Randuin's Omen", 2700, "Health", "Armor"),
                Item(4401, "Force of Nature", 2800, "Health", "SpellBlock"),
                Item(3065, "Spirit Visage", 2700, "Health", "SpellBlock"),

                // Critical strike items.
                Crit(3031, "Infinity Edge"),
                Crit(3094, "Rapid Firecannon", "AttackSpeed"),
                Crit(3036, "Lord Dominik's Regards"),

                // Boots, the support quest item and a component.
                Boots(3020, "Sorcerer's Shoes"),
                Boots(3158, "Ionian Boots of Lucidity"),
                Boots(3009, "Boots of Swiftness"),
                new DataDragonItem { Id = 3865, Name = "World Atlas", Gold = 400, Tags = new List<string> { "Health", "GoldPer", "Lane" }, Into = 1 },
                new DataDragonItem { Id = 3867, Name = "Bounty of Worlds", Gold = 400, Tags = new List<string> { "Health", "GoldPer", "Vision", "Lane" }, Into = 5 },
                new DataDragonItem { Id = 3871, Name = "Zaz'Zak's Realmspike", Gold = 400, Tags = new List<string> { "Health", "GoldPer", "Vision", "Lane" }, From = new List<int> { 3867 }, Depth = 2 },
                new DataDragonItem { Id = 1082, Name = "Dark Seal", Gold = 350, Tags = new List<string> { "SpellDamage" }, Into = 1 },
            };

            return new DataDragonCatalog { Version = "test", Items = items.ToDictionary(x => x.Id) };
        }

        private static DataDragonItem Ap(int id, string name, params string[] tags)
        {
            var item = Item(id, name, 2600, new[] { "SpellDamage" }.Concat(tags).ToArray());
            item.Stats["FlatMagicDamageMod"] = 60;
            return item;
        }

        private static DataDragonItem Crit(int id, string name, params string[] tags)
        {
            var item = Item(id, name, 3000, new[] { "Damage", "CriticalStrike" }.Concat(tags).ToArray());
            item.Stats["FlatPhysicalDamageMod"] = 50;
            item.Stats["FlatCritChanceMod"] = 0.25;
            return item;
        }

        private static DataDragonItem Boots(int id, string name)
            => new DataDragonItem { Id = id, Name = name, Gold = 1100, Depth = 2, Tags = new List<string> { "Boots" } };

        private static DataDragonItem Item(int id, string name, int gold, params string[] tags)
        {
            var item = new DataDragonItem { Id = id, Name = name, Gold = gold, Tags = tags.ToList() };
            if (tags.Contains("Health"))
            {
                item.Stats["FlatHPPoolMod"] = 200;
            }

            if (tags.Contains("Armor"))
            {
                item.Stats["FlatArmorMod"] = 40;
            }

            return item;
        }
    }
}
