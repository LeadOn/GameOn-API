// <copyright file="PokelolArchetypesTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using Xunit;

    /// <summary>
    /// The archetype a build reads as: "Support" comes from the support items (the quest item alone is enough), never
    /// from the position.
    /// </summary>
    public class PokelolArchetypesTests
    {
        /// <summary>
        /// Annie support with the quest item and mage items is a support build: the support item decides.
        /// </summary>
        [Fact]
        public void AnnieSupportWithMageItemsReadsAsSupport()
        {
            var items = new[] { 3871, 3118, 4646, 4645, 3020, 3116 };

            Assert.Equal("Support", PokelolArchetypes.ClassifyItems(items, PokelolTestData.Catalog));
        }

        /// <summary>
        /// A short game ended with the support item does not betray an AP build, but counts for a support build.
        /// </summary>
        [Fact]
        public void SupportItemCountsInAGameOnlyForASupportBuild()
        {
            var items = new[] { 3871, 3118, 4646, 3020 };

            Assert.Equal("AP", PokelolArchetypes.FairLabel(items, PokelolTestData.Catalog, "AP"));
            Assert.Equal("Support", PokelolArchetypes.FairLabel(items, PokelolTestData.Catalog, "Support"));
        }

        /// <summary>
        /// The quest item's last form is a finished item; its earlier forms are not.
        /// </summary>
        [Fact]
        public void LastSupportItemIsFinished()
        {
            Assert.True(PokelolArchetypes.IsFinishedItem(3871, PokelolTestData.Catalog));
            Assert.False(PokelolArchetypes.IsFinishedItem(3865, PokelolTestData.Catalog));
            Assert.False(PokelolArchetypes.IsFinishedItem(3867, PokelolTestData.Catalog));
        }

        /// <summary>
        /// One enchanter item among mage items does not make a support.
        /// </summary>
        [Fact]
        public void OneEnchanterItemAmongMageItemsReadsAsAp()
        {
            var items = new[] { 3118, 2065, 4646, 3020 };

            Assert.Equal("AP", PokelolArchetypes.ClassifyItems(items, PokelolTestData.Catalog));
        }

        /// <summary>
        /// An enchanter build is a support build, quest item or not.
        /// </summary>
        [Fact]
        public void EnchanterBuildReadsAsSupport()
        {
            Assert.Equal("Support", PokelolArchetypes.ClassifyItems(new[] { 3871, 6617, 3107, 2065, 3504, 3158 }, PokelolTestData.Catalog));
            Assert.Equal("Support", PokelolArchetypes.ClassifyItems(new[] { 6617, 3107, 3222, 3158 }, PokelolTestData.Catalog));
        }

        /// <summary>
        /// A tank support build (Locket, Knight's Vow, Zeke's) is a support build.
        /// </summary>
        [Fact]
        public void TankSupportBuildReadsAsSupport()
        {
            var items = new[] { 3871, 3190, 3109, 3050, 3075, 3020 };

            Assert.Equal("Support", PokelolArchetypes.ClassifyItems(items, PokelolTestData.Catalog));
        }

        /// <summary>
        /// The quest item alone is a support build.
        /// </summary>
        [Fact]
        public void QuestItemAloneReadsAsSupport()
        {
            Assert.Equal("Support", PokelolArchetypes.ClassifyItems(new[] { 3871, 3020 }, PokelolTestData.Catalog));
        }
    }
}
