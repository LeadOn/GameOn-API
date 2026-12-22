// <copyright file="PokelolAccessTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// PokeLoL is for the players an admin allowed, one by one, and only once it is open.
    /// </summary>
    public class PokelolAccessTests
    {
        private static readonly DateTime Now = new DateTime(2027, 1, 12, 18, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Closed, it is to everyone; open, only an allowed player or the admin space goes through.
        /// </summary>
        /// <param name="isOpen">Whether it is open.</param>
        /// <param name="isAllowed">Whether the caller has access.</param>
        /// <param name="isAdminPass">Whether an admin asks for a route of the admin space.</param>
        /// <param name="expected">The refusal, null when it goes on.</param>
        [Theory]
        [InlineData(false, false, false, "closed")]
        [InlineData(false, true, true, "closed")]
        [InlineData(true, false, false, "no_access")]
        [InlineData(true, true, false, null)]
        [InlineData(true, false, true, null)]
        public void OnlyAllowedPlayersGoThrough(bool isOpen, bool isAllowed, bool isAdminPass, string? expected)
        {
            Assert.Equal(expected, PokelolAccess.Refusal(isOpen, isAllowed, isAdminPass));
        }

        /// <summary>
        /// A new account has no access, even in the crew; given, it carries its date, kept when given again and dropped
        /// when taken back.
        /// </summary>
        [Fact]
        public void AccessIsGivenAndTakenBack()
        {
            var player = new Player { InCrew = true };
            Assert.False(player.PokelolAccess);

            PokelolAccess.Set(player, true, Now);
            PokelolAccess.Set(player, true, Now.AddDays(1));
            Assert.Equal((true, Now), (player.PokelolAccess, player.PokelolAccessSince!.Value));

            PokelolAccess.Set(player, false, Now.AddDays(2));
            Assert.False(player.PokelolAccess);
            Assert.Null(player.PokelolAccessSince);

            PokelolAccess.Set(player, true, Now.AddDays(3));
            Assert.Equal(Now.AddDays(3), player.PokelolAccessSince);
        }

        /// <summary>
        /// A run going on when its player gets access back leaves out the games played without it.
        /// </summary>
        [Fact]
        public void TheGamesPlayedWithoutAccessAreLeftOut()
        {
            var opening = Now.AddDays(-10);

            Assert.Equal(Now, PokelolOpening.GamesSince(Now.AddDays(-40), Now.AddDays(-20), opening, Now));
            Assert.Equal(Now.AddDays(2), PokelolOpening.GamesSince(Now.AddDays(2), null, opening, Now));
        }
    }
}
