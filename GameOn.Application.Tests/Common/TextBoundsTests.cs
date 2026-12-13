// <copyright file="TextBoundsTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Common
{
    using GameOn.Application.Common.Services;
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using Xunit;

    /// <summary>
    /// Client strings kept within their columns, and the helpers that name what a client sends.
    /// </summary>
    public class TextBoundsTests
    {
        /// <summary>
        /// A value that fits, or null, is kept as it is.
        /// </summary>
        /// <param name="value">Value.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("abcde")]
        public void ClipKeepsWhatFits(string? value)
        {
            Assert.Equal(value, TextBounds.Clip(value, 5));
        }

        /// <summary>
        /// A longer value is cut to the column's length.
        /// </summary>
        [Fact]
        public void ClipCutsToTheLength()
        {
            Assert.Equal("abc", TextBounds.Clip("abcdef", 3));
        }

        /// <summary>
        /// A cut never leaves half of an emoji behind.
        /// </summary>
        [Fact]
        public void ClipNeverSplitsASurrogatePair()
        {
            Assert.Equal("ab", TextBounds.Clip("ab😀cd", 3));
        }

        /// <summary>
        /// Fields that fit, empty optional ones included, raise no problem.
        /// </summary>
        [Fact]
        public void NoProblemWhenEverythingFits()
        {
            Assert.Null(TextBounds.Problem(new TextField("nickname", "Val", 50, true), new TextField("fullName", null, 100)));
        }

        /// <summary>
        /// The first field too long is named with its length.
        /// </summary>
        [Fact]
        public void ProblemNamesTheFirstFieldTooLong()
        {
            var problem = TextBounds.Problem(
                new TextField("nickname", "Val", 50, true),
                new TextField("fullName", new string('x', 101), 100),
                new TextField("other", new string('x', 20), 10));

            Assert.Equal("fullName is longer than 100 characters.", problem);
        }

        /// <summary>
        /// A required field left empty is refused, an optional one is not.
        /// </summary>
        /// <param name="value">Value sent.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void RequiredFieldCannotBeEmpty(string? value)
        {
            Assert.Equal("nickname is required.", TextBounds.Problem(new TextField("nickname", value, 50, true)));
            Assert.Null(TextBounds.Problem(new TextField("nickname", value, 50)));
        }

        /// <summary>
        /// A picture is named after its content type, whatever the file name.
        /// </summary>
        /// <param name="contentType">Content type.</param>
        /// <param name="expected">Extension expected.</param>
        [Theory]
        [InlineData("image/jpeg", ".jpg")]
        [InlineData("image/PNG", ".png")]
        [InlineData("image/gif", ".gif")]
        [InlineData("image/webp", ".webp")]
        [InlineData("application/pdf", null)]
        [InlineData(null, null)]
        public void PictureExtensionComesFromTheContentType(string? contentType, string? expected)
        {
            Assert.Equal(expected, PictureFiles.Extension(contentType));
        }

        /// <summary>
        /// Only Riot-shaped match IDs are accepted.
        /// </summary>
        /// <param name="matchId">Value.</param>
        /// <param name="expected">Whether it is accepted.</param>
        [Theory]
        [InlineData("EUW1_7412345678", true)]
        [InlineData("na1_1", true)]
        [InlineData("EUW1-7412345678", false)]
        [InlineData("EUW1_", false)]
        [InlineData("EUW1_74123456781234567890123", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void MatchIdFormat(string? matchId, bool expected)
        {
            Assert.Equal(expected, LoLMatchIdFormat.IsValid(matchId));
        }
    }
}
