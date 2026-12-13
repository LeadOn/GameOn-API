// <copyright file="ValMapZoneResolverTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Valorant.Matches
{
    using GameOn.Application.Valorant.Matches.Services;
    using GameOn.External.ValorantApi.Models.DTOs;
    using Xunit;

    /// <summary>
    /// The zone of a map a position falls in, and its projection onto the minimap.
    /// </summary>
    public class ValMapZoneResolverTests
    {
        /// <summary>
        /// The zone is the nearest callout, named after its super region and region.
        /// </summary>
        [Fact]
        public void NearestCalloutIsTheZone()
        {
            var map = Map(
                Callout("A", "Main", 1000, 1000),
                Callout("B", "Long", -2000, 500),
                Callout("Mid", "Courtyard", 0, 0));

            Assert.Equal("A Main", ValMapZoneResolver.Resolve(map, 900, 1200));
            Assert.Equal("B Long", ValMapZoneResolver.Resolve(map, -1500, 400));
            Assert.Equal("Mid Courtyard", ValMapZoneResolver.Resolve(map, 100, -100));
        }

        /// <summary>
        /// A callout without a super region is named after its region alone, without a leading space.
        /// </summary>
        [Fact]
        public void CalloutWithoutSuperRegionKeepsTheRegion()
        {
            var map = Map(Callout(null, "Market", 0, 0));

            Assert.Equal("Market", ValMapZoneResolver.Resolve(map, 10, 10));
        }

        /// <summary>
        /// Callouts without a location or a region name are skipped, even when nearer.
        /// </summary>
        [Fact]
        public void SkipsUnusableCallouts()
        {
            var map = Map(
                new ValorantApiCalloutDto { SuperRegionName = "A", RegionName = "Site", Location = null },
                Callout("A", "   ", 0, 0),
                Callout("B", "Site", 5000, 5000));

            Assert.Equal("B Site", ValMapZoneResolver.Resolve(map, 0, 0));
        }

        /// <summary>
        /// Without a map, callouts, a usable callout or a position, there is no zone.
        /// </summary>
        [Fact]
        public void NoZoneWithoutData()
        {
            var map = Map(Callout("A", "Main", 0, 0));

            Assert.Null(ValMapZoneResolver.Resolve(null, 0, 0));
            Assert.Null(ValMapZoneResolver.Resolve(new ValorantApiMapDto { Callouts = null }, 0, 0));
            Assert.Null(ValMapZoneResolver.Resolve(new ValorantApiMapDto { Callouts = new List<ValorantApiCalloutDto>() }, 0, 0));
            Assert.Null(ValMapZoneResolver.Resolve(Map(Callout("A", null, 0, 0)), 0, 0));
            Assert.Null(ValMapZoneResolver.Resolve(map, null, 0));
            Assert.Null(ValMapZoneResolver.Resolve(map, 0, null));
        }

        /// <summary>
        /// The minimap swaps the axes: its X comes from the game Y, its Y from the game X.
        /// </summary>
        [Fact]
        public void MinimapSwapsTheAxes()
        {
            var map = new ValorantApiMapDto { XMultiplier = 0.0001, YMultiplier = -0.0002, XScalarToAdd = 0.5, YScalarToAdd = 0.25 };

            var point = ValMapZoneResolver.ToMinimap(map, 1000, 2000);

            Assert.NotNull(point);
            Assert.Equal(0.7, point.Value.X, 10);
            Assert.Equal(0.05, point.Value.Y, 10);
        }

        /// <summary>
        /// Without a map or a transform, there is no projection; one multiplier is enough to project.
        /// </summary>
        [Fact]
        public void MinimapNeedsATransform()
        {
            Assert.Null(ValMapZoneResolver.ToMinimap(null, 1, 1));
            Assert.Null(ValMapZoneResolver.ToMinimap(new ValorantApiMapDto { XScalarToAdd = 0.5, YScalarToAdd = 0.5 }, 1, 1));
            Assert.NotNull(ValMapZoneResolver.ToMinimap(new ValorantApiMapDto { XMultiplier = 0.0001 }, 1, 1));
        }

        private static ValorantApiMapDto Map(params ValorantApiCalloutDto[] callouts)
            => new() { Callouts = callouts.ToList() };

        private static ValorantApiCalloutDto Callout(string? superRegion, string? region, double x, double y)
            => new() { SuperRegionName = superRegion, RegionName = region, Location = new ValorantApiVectorDto { X = x, Y = y } };
    }
}
