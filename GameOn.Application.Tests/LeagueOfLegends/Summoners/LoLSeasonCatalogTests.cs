// <copyright file="LoLSeasonCatalogTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Summoners
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// Tests for <see cref="LoLSeasonCatalog"/>.
    /// </summary>
    public class LoLSeasonCatalogTests
    {
        private static readonly LoLSeason[] Known =
        {
            new LoLSeason { Id = 23, StartsOn = new DateTime(2026, 7, 29, 11, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2027, 1, 6, 23, 59, 0, DateTimeKind.Utc), Year = 2026, Split = 3, RankedSeason = "S2026" },
            new LoLSeason { Id = 24, StartsOn = new DateTime(2027, 1, 7, 12, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2027, 4, 6, 22, 59, 0, DateTimeKind.Utc), Year = 2027, Split = 1, RankedSeason = "S2027" },
        };

        /// <summary>
        /// A split is named by its year and number; a season before 2023 keeps its own name.
        /// </summary>
        [Fact]
        public void SplitName_NamesYearAndSplit()
        {
            Assert.Equal("2026 · Split 3", LoLSeasonCatalog.SplitName(Known[0]));
            Assert.Equal("S9", LoLSeasonCatalog.SplitName(new LoLSeason { Id = 9, Year = 2019, RankedSeason = "S9" }));
        }

        /// <summary>
        /// A later split of the same year joins the ranked season of the split before it.
        /// </summary>
        [Fact]
        public void FromClient_LaterSplitJoinsTheYearsRankedSeason()
        {
            var season = LoLSeasonCatalog.FromClient(
                new LoLClientSeasonDto { Id = 25, Split = 2, TotalSplits = 3, StartsOn = new DateTime(2027, 4, 7, 11, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2027, 8, 1, 0, 0, 0, DateTimeKind.Utc) },
                Known);

            Assert.Equal(25, season.Id);
            Assert.Equal(2027, season.Year);
            Assert.Equal(2, season.Split);
            Assert.Equal("S2027", season.RankedSeason);
        }

        /// <summary>
        /// A first split opens a ranked season named after its year.
        /// </summary>
        [Fact]
        public void FromClient_FirstSplitOpensARankedSeason()
        {
            var season = LoLSeasonCatalog.FromClient(
                new LoLClientSeasonDto { Id = 27, Split = 1, TotalSplits = 3, StartsOn = new DateTime(2028, 1, 8, 12, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2028, 4, 1, 0, 0, 0, DateTimeKind.Utc) },
                Known);

            Assert.Equal("S2028", season.RankedSeason);
        }
    }
}
