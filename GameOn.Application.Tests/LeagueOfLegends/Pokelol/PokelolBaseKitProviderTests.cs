// <copyright file="PokelolBaseKitProviderTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.OpGg.Interfaces;
    using GameOn.External.OpGg.Models;
    using Microsoft.Extensions.Logging.Abstractions;
    using Xunit;

    /// <summary>
    /// The base build given to a starter through the provider, OP.GG answering.
    /// </summary>
    public class PokelolBaseKitProviderTests
    {
        /// <summary>
        /// Two reads of the same run (a reload, a second tab) give the starter the same OP.GG build, its archetype read
        /// from the items.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SameRunGetsTheSameBuild()
        {
            var provider = new PokelolBaseKitProvider(new FakeOpgg(), NullLogger<PokelolBaseKitProvider>.Instance);
            var ctx = new PokelolContext { Catalog = PokelolTestData.Catalog };

            var first = StarterRun(number: 5);
            var second = StarterRun(number: 5);
            await provider.Fill(first, ctx, CancellationToken.None);
            await provider.Fill(second, ctx, CancellationToken.None);

            var a = first.StarterOptions.Single();
            var b = second.StarterOptions.Single();
            Assert.Equal("opgg", a.Kit!.From);
            Assert.True(a.Kit.Recorded);
            Assert.Equal(a.Kit.Items, b.Kit!.Items);
            Assert.Equal(a.Kit.Keystone, b.Kit.Keystone);
            Assert.Equal(a.Kit.Role, b.Kit.Role);
            Assert.Equal(PokelolArchetypes.ClassifyItems(a.Kit.Items, PokelolTestData.Catalog), a.Build);

            // This seed draws a mid build: mage items, no support item.
            Assert.Equal("AP", a.Build);
        }

        /// <summary>
        /// A build drawn before the support item made a support build is corrected while the champion has not played:
        /// archetype and runes.
        /// </summary>
        [Fact]
        public void UnplayedSupportBuildIsRepaired()
        {
            var provider = new PokelolBaseKitProvider(new FakeOpgg(), NullLogger<PokelolBaseKitProvider>.Instance);
            var run = StarterRun(number: 3);
            var option = run.StarterOptions.Single();
            option.Build = "AP";
            option.Kit = new PokelolKit { Items = new List<int> { 3871, 3118, 4645, 3020, 3116, 3152 }, Keystone = 8112, From = "snapshot", Role = "Support", Recorded = true };

            provider.Ensure(run, new PokelolContext { Catalog = PokelolTestData.Catalog });

            Assert.Equal("Support AP", option.Build);
            Assert.True(PokelolArchetypes.KeystoneFits("Support AP", option.Kit.Keystone), $"keystone {option.Kit.Keystone}");
            Assert.Equal(option.Kit.Keystone, option.Kit.Page!.Keystone);
        }

        /// <summary>
        /// The summoner spells are drawn with the build and stay with it once the champion joins the run: they are
        /// imposed from its first game, not fixed by it.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DrawnBuildComesWithItsSpells()
        {
            var provider = new PokelolBaseKitProvider(new FakeOpgg(), NullLogger<PokelolBaseKitProvider>.Instance);
            var ctx = new PokelolContext { Catalog = PokelolTestData.Catalog, Now = DateTime.UtcNow };
            var run = StarterRun(number: 5);
            var champion = new PokelolChampion { Uid = "c1", ChampionId = "Annie", Key = PokelolTestData.Annie, Name = "Annie", Status = "alive", Build = "AP" };
            run.Champions.Add(champion);

            await provider.Fill(run, ctx, CancellationToken.None);

            var option = run.StarterOptions.Single().Kit!;
            Assert.Equal(PokelolBuildPool.DefaultSpells(option.Role), option.Spells);
            Assert.Equal(2, option.Spells.Count);
            Assert.Equal("opgg", champion.Kit.From);
            Assert.Equal(PokelolBuildPool.DefaultSpells(champion.Kit.Role), champion.Kit.Spells);
            Assert.Equal(2, champion.Kit.Spells.Count);
        }

        /// <summary>
        /// A build drawn before its spells were kept gets them back while the champion has not played; a champion
        /// that played keeps the ones its games fixed.
        /// </summary>
        [Fact]
        public void UnplayedBuildGetsItsSpellsBack()
        {
            var provider = new PokelolBaseKitProvider(new FakeOpgg(), NullLogger<PokelolBaseKitProvider>.Instance);
            var run = StarterRun(number: 5);
            var option = run.StarterOptions.Single();
            option.Kit = new PokelolKit { Items = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 }, Keystone = 8112, From = "snapshot", Role = "Mid", Recorded = true };
            var played = new PokelolChampion
            {
                Uid = "c1",
                Key = PokelolTestData.Annie,
                Name = "Annie",
                Status = "alive",
                Build = "AP",
                Stats = new PokelolChampionStats { Games = 2 },
                Kit = new PokelolKit { Items = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 }, Keystone = 8112, From = "opgg", Role = "Mid", Recorded = true },
            };
            run.Champions.Add(played);

            provider.Ensure(run, new PokelolContext { Catalog = PokelolTestData.Catalog });

            Assert.Equal(new List<int> { 4, 14 }, option.Kit.Spells);
            Assert.Empty(played.Kit.Spells);
        }

        /// <summary>
        /// Once OP.GG has fixed the build, another read leaves it alone.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task FixedBuildIsKept()
        {
            var provider = new PokelolBaseKitProvider(new FakeOpgg(), NullLogger<PokelolBaseKitProvider>.Instance);
            var ctx = new PokelolContext { Catalog = PokelolTestData.Catalog };
            var run = StarterRun(number: 9);

            await provider.Fill(run, ctx, CancellationToken.None);
            var kit = run.StarterOptions.Single().Kit;
            var changed = await provider.Fill(run, ctx, CancellationToken.None);

            Assert.False(changed);
            Assert.Same(kit, run.StarterOptions.Single().Kit);
        }

        private static PokelolRunState StarterRun(int number) => new PokelolRunState
        {
            PlayerId = 7,
            Number = number,
            StarterOptions = new List<PokelolStarterOption>
            {
                new PokelolStarterOption { ChampionId = "Annie", Key = PokelolTestData.Annie, Name = "Annie", Build = "AP" },
            },
        };

        private sealed class FakeOpgg : IOpggBuildService
        {
            public Task<IReadOnlyList<OpggPositionBuilds>> GetChampionBuilds(string championKey, CancellationToken cancellationToken)
                => Task.FromResult<IReadOnlyList<OpggPositionBuilds>>(championKey == PokelolTestData.Annie ? PokelolTestData.AnniePositions() : new List<OpggPositionBuilds>());

            public Task<IReadOnlyDictionary<string, string>> GetMainPositions(CancellationToken cancellationToken)
                => Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string> { [PokelolTestData.Annie] = "MID" });
        }
    }
}
