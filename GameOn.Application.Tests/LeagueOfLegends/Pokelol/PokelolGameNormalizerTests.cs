// <copyright file="PokelolGameNormalizerTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Domain;
    using Xunit;

    /// <summary>
    /// A stored game, as the engine reads it.
    /// </summary>
    public class PokelolGameNormalizerTests
    {
        /// <summary>
        /// A bot laner's boots, moved out of the six slots by the role quest, are one of the items held.
        /// </summary>
        [Fact]
        public void TheRoleBoundItemIsHeld()
        {
            var me = new LoLGameParticipant
            {
                Puuid = "me",
                TeamId = 100,
                ChampionId = 22,
                Item0 = 3031,
                Item1 = 3032,
                Item2 = 6675,
                Item3 = 3036,
                Item4 = 3046,
                Item5 = 3072,
                Item6 = 3363,
                RoleBoundItem = 3006,
                GameEndedInSurrender = true,
            };
            var game = new LoLGame
            {
                GameId = 7,
                MatchId = "EUW1_7",
                GameStart = DateTime.UtcNow.AddMinutes(-40),
                GameEnd = DateTime.UtcNow,
                LeagueOfLegendsGameParticipants = new List<LoLGameParticipant> { me },
                LeagueOfLegendsGameTeams = new List<LoLGameTeam>(),
            };

            var normalized = PokelolGameNormalizer.Normalize(game, "me", new List<LoLGameTimelineEvent>())!;

            Assert.Equal(new List<int> { 3031, 3032, 6675, 3036, 3046, 3072, 3363, 3006 }, normalized.Me.Items);
            Assert.True(normalized.Surrender);
            me.Win = true;
            Assert.False(PokelolGameNormalizer.Normalize(game, "me", new List<LoLGameTimelineEvent>())!.Surrender);
        }
    }
}
