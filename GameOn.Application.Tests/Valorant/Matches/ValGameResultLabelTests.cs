// <copyright file="ValGameResultLabelTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.Valorant.Matches
{
    using GameOn.Application.Valorant.Matches.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// The outcome label of a participation, as the recent results expose it.
    /// </summary>
    public class ValGameResultLabelTests
    {
        /// <summary>
        /// A win is a win, a game without a winner a draw, anything else a loss.
        /// </summary>
        /// <param name="win">Whether the participant won.</param>
        /// <param name="isDraw">Whether the game ended without a winning team.</param>
        /// <param name="expected">Label expected.</param>
        [Theory]
        [InlineData(true, false, ValGameResultLabel.Win)]
        [InlineData(true, true, ValGameResultLabel.Win)]
        [InlineData(false, true, ValGameResultLabel.Draw)]
        [InlineData(false, false, ValGameResultLabel.Loss)]
        public void LabelsTheOutcome(bool win, bool isDraw, string expected)
        {
            Assert.Equal(expected, ValGameResultLabel.From(win, isDraw));
        }

        /// <summary>
        /// The labels are the strings the fronts read.
        /// </summary>
        [Fact]
        public void LabelsAreTheFrontContract()
        {
            Assert.Equal("Win", ValGameResultLabel.Win);
            Assert.Equal("Loss", ValGameResultLabel.Loss);
            Assert.Equal("Draw", ValGameResultLabel.Draw);
        }

        /// <summary>
        /// The draw flag of the performance line follows the same rule: a lost game without a winning team.
        /// </summary>
        /// <param name="win">Whether the participant won.</param>
        /// <param name="winningTeamId">Winning team of the game.</param>
        /// <param name="expected">Label expected.</param>
        [Theory]
        [InlineData(true, "Blue", ValGameResultLabel.Win)]
        [InlineData(false, "Red", ValGameResultLabel.Loss)]
        [InlineData(false, null, ValGameResultLabel.Draw)]
        public void PerformanceLineDrawMatchesTheLabel(bool win, string? winningTeamId, string expected)
        {
            var participant = new ValGameParticipant
            {
                PlayerId = 1,
                MatchId = "match",
                TeamId = "Blue",
                Win = win,
                Game = new ValGame { MatchId = "match", WinningTeamId = winningTeamId },
            };

            var line = ValPerformanceLine.Projection.Compile()(participant);

            Assert.Equal(expected, ValGameResultLabel.From(line.Win, line.IsDraw));
        }
    }
}
