// <copyright file="NuzlolArchetypesTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Nuzlol
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.External.DataDragon.Models;
    using Xunit;

    /// <summary>
    /// The archetype a build reads as: "Support" comes from the support items (the quest item alone is enough), never
    /// from the position.
    /// </summary>
    public class NuzlolArchetypesTests
    {
        /// <summary>
        /// The starting items are never judged by a build, whatever their price becomes: Doran's items, the Dark
        /// Seal, the Cull and a jungle pet.
        /// </summary>
        [Fact]
        public void StartingItemsAreNeverJudged()
        {
            var catalog = new DataDragonCatalog
            {
                Version = "test",
                Items = new Dictionary<int, DataDragonItem>
                {
                    [1055] = new DataDragonItem { Id = 1055, Name = "Doran's Blade", Gold = 950, Tags = new List<string> { "Damage", "Lane" } },
                    [1120] = new DataDragonItem { Id = 1120, Name = "Doran's Helm", Gold = 450, Tags = new List<string> { "Health", "Lane" } },
                    [1082] = new DataDragonItem { Id = 1082, Name = "Dark Seal", Gold = 350, Tags = new List<string> { "SpellDamage" }, Into = 1 },
                    [1101] = new DataDragonItem { Id = 1101, Name = "Scorchclaw Pup", Gold = 450, Tags = new List<string> { "Jungle" } },
                    [3089] = new DataDragonItem { Id = 3089, Name = "Rabadon's Deathcap", Gold = 3600, Tags = new List<string> { "SpellDamage" } },
                    [3041] = new DataDragonItem { Id = 3041, Name = "Mejai's Soulstealer", Gold = 1500, Tags = new List<string> { "SpellDamage" }, From = new List<int> { 1082 }, Depth = 2 },
                },
            };

            Assert.All(new[] { 1055, 1120, 1082, 1101 }, id => Assert.True(NuzlolArchetypes.IsStarterItem(id, catalog)));
            Assert.Empty(NuzlolArchetypes.FinishedOf(new[] { 1055, 1120, 1082, 1101 }, catalog));
            Assert.Equal(new List<int> { 3089 }, NuzlolArchetypes.FinishedOf(new[] { 1055, 3089 }, catalog));

            // The Dark Seal is free, Mejai's is not: it is judged like any finished item outside the build.
            Assert.False(NuzlolArchetypes.IsStarterItem(3041, catalog));
            Assert.Equal(new List<int> { 3041 }, NuzlolArchetypes.FinishedOf(new[] { 1082, 3041 }, catalog));
            Assert.False(NuzlolArchetypes.InBuildTree(3041, new HashSet<int> { 3089 }, catalog));
        }

        /// <summary>
        /// A damage support (Support AP, Support AD) needs the support quest item in its build; the other archetypes
        /// do not move.
        /// </summary>
        [Fact]
        public void ADamageSupportNeedsTheQuestItem()
        {
            var ap = new[] { 3118, 4646, 4645 };

            Assert.Equal("AP", NuzlolArchetypes.ForKit("Support AP", ap, NuzlolTestData.Catalog));
            Assert.Equal("Lethality", NuzlolArchetypes.ForKit("Support AD", ap, NuzlolTestData.Catalog));
            Assert.Equal("Support AP", NuzlolArchetypes.ForKit("Support AP", new[] { 3871, 3118, 4646 }, NuzlolTestData.Catalog));
            Assert.Equal("Enchanter", NuzlolArchetypes.ForKit("Enchanter", ap, NuzlolTestData.Catalog));
        }

        /// <summary>
        /// Annie support with the quest item and mage items is a support build, an AP one: the support item decides.
        /// </summary>
        [Fact]
        public void AnnieSupportWithMageItemsReadsAsSupportAp()
        {
            var items = new[] { 3871, 3118, 4646, 4645, 3020, 3116 };

            Assert.Equal("Support AP", NuzlolArchetypes.ClassifyItems(items, NuzlolTestData.Catalog));
        }

        /// <summary>
        /// A short game ended with the support item does not betray an AP build, but counts for a support build.
        /// </summary>
        [Fact]
        public void SupportItemCountsInAGameOnlyForASupportBuild()
        {
            var items = new[] { 3871, 3118, 4646, 3020 };

            Assert.Equal("AP", NuzlolArchetypes.FairLabel(items, NuzlolTestData.Catalog, "AP"));
            Assert.Equal("Support AP", NuzlolArchetypes.FairLabel(items, NuzlolTestData.Catalog, "Support AP"));
        }

        /// <summary>
        /// The quest item's last form is a finished item; its earlier forms are not.
        /// </summary>
        [Fact]
        public void LastSupportItemIsFinished()
        {
            Assert.True(NuzlolArchetypes.IsFinishedItem(3871, NuzlolTestData.Catalog));
            Assert.False(NuzlolArchetypes.IsFinishedItem(3865, NuzlolTestData.Catalog));
            Assert.False(NuzlolArchetypes.IsFinishedItem(3867, NuzlolTestData.Catalog));
        }

        /// <summary>
        /// One enchanter item among mage items does not make a support.
        /// </summary>
        [Fact]
        public void OneEnchanterItemAmongMageItemsReadsAsAp()
        {
            var items = new[] { 3118, 2065, 4646, 3020 };

            Assert.Equal("AP", NuzlolArchetypes.ClassifyItems(items, NuzlolTestData.Catalog));
        }

        /// <summary>
        /// An enchanter build reads as Enchanter, quest item or not.
        /// </summary>
        [Fact]
        public void EnchanterBuildReadsAsEnchanter()
        {
            Assert.Equal("Enchanter", NuzlolArchetypes.ClassifyItems(new[] { 3871, 6617, 3107, 2065, 3504, 3158 }, NuzlolTestData.Catalog));
            Assert.Equal("Enchanter", NuzlolArchetypes.ClassifyItems(new[] { 6617, 3107, 3222, 3158 }, NuzlolTestData.Catalog));
        }

        /// <summary>
        /// A tank support build (Locket, Knight's Vow, Zeke's) reads as Support tank.
        /// </summary>
        [Fact]
        public void TankSupportBuildReadsAsSupportTank()
        {
            var items = new[] { 3871, 3190, 3109, 3050, 3075, 3020 };

            Assert.Equal("Support tank", NuzlolArchetypes.ClassifyItems(items, NuzlolTestData.Catalog));
        }

        /// <summary>
        /// The quest item alone does not tell which support build it is (Enchanter, tank, AP, AD): nothing to read.
        /// </summary>
        [Fact]
        public void QuestItemAloneTellsNoArchetype()
        {
            Assert.Null(NuzlolArchetypes.ClassifyItems(new[] { 3871, 3020 }, NuzlolTestData.Catalog));
        }
    }
}
