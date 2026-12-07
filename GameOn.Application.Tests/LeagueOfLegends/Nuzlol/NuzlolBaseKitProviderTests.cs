// <copyright file="NuzlolBaseKitProviderTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Nuzlol
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.External.OpGg.Interfaces;
    using GameOn.External.OpGg.Models;
    using Microsoft.Extensions.Logging.Abstractions;
    using Xunit;

    /// <summary>
    /// The base build given to a starter through the provider, OP.GG answering.
    /// </summary>
    public class NuzlolBaseKitProviderTests
    {
        /// <summary>
        /// Two reads of the same run (a reload, a second tab) give the starter the same OP.GG build, its archetype read
        /// from the items.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SameRunGetsTheSameBuild()
        {
            var provider = new NuzlolBaseKitProvider(new FakeOpgg(), NullLogger<NuzlolBaseKitProvider>.Instance);
            var ctx = new NuzlolContext { Catalog = NuzlolTestData.Catalog };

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
            Assert.Equal(NuzlolArchetypes.ClassifyItems(a.Kit.Items, NuzlolTestData.Catalog), a.Build);

            // Annie's builds are all mage builds: AP, whatever position was drawn.
            Assert.Equal("AP", a.Build);
        }

        /// <summary>
        /// Once OP.GG has fixed the build, another read leaves it alone.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task FixedBuildIsKept()
        {
            var provider = new NuzlolBaseKitProvider(new FakeOpgg(), NullLogger<NuzlolBaseKitProvider>.Instance);
            var ctx = new NuzlolContext { Catalog = NuzlolTestData.Catalog };
            var run = StarterRun(number: 9);

            await provider.Fill(run, ctx, CancellationToken.None);
            var kit = run.StarterOptions.Single().Kit;
            var changed = await provider.Fill(run, ctx, CancellationToken.None);

            Assert.False(changed);
            Assert.Same(kit, run.StarterOptions.Single().Kit);
        }

        private static NuzlolRunState StarterRun(int number) => new NuzlolRunState
        {
            PlayerId = 7,
            Number = number,
            StarterOptions = new List<NuzlolStarterOption>
            {
                new NuzlolStarterOption { ChampionId = "Annie", Key = NuzlolTestData.Annie, Name = "Annie", Build = "AP" },
            },
        };

        private sealed class FakeOpgg : IOpggBuildService
        {
            public Task<IReadOnlyList<OpggPositionBuilds>> GetChampionBuilds(string championKey, CancellationToken cancellationToken)
                => Task.FromResult<IReadOnlyList<OpggPositionBuilds>>(championKey == NuzlolTestData.Annie ? NuzlolTestData.AnniePositions() : new List<OpggPositionBuilds>());

            public Task<IReadOnlyDictionary<string, string>> GetMainPositions(CancellationToken cancellationToken)
                => Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string> { [NuzlolTestData.Annie] = "MID" });
        }
    }
}
