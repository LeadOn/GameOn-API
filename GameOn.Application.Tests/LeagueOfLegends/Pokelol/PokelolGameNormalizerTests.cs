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
            Assert.False(normalized.AfkTeammate);
            me.Challenges = new LoLGameParticipantChallenge { HadAfkTeammate = 1, DragonTakedowns = 1, TurretTakedowns = 2 };
            Assert.Null(normalized.Me.Objectives);
            normalized = PokelolGameNormalizer.Normalize(game, "me", new List<LoLGameTimelineEvent>())!;
            Assert.Equal((true, 3), (normalized.AfkTeammate, normalized.Me.Objectives));

            me.Win = true;
            normalized = PokelolGameNormalizer.Normalize(game, "me", new List<LoLGameTimelineEvent>())!;
            Assert.Equal((false, false), (normalized.Surrender, normalized.AfkTeammate));
        }

        /// <summary>
        /// The champions the player could not pick: those banned by either side, and those the others played, the enemies' in a
        /// draft only.
        /// </summary>
        [Fact]
        public void BannedAndTakenChampionsAreGone()
        {
            var game = new LoLGame
            {
                MatchId = "EUW1_8",
                QueueId = 420,
                LeagueOfLegendsGameParticipants = new List<LoLGameParticipant>
                {
                    new LoLGameParticipant { Puuid = "me", TeamId = 100, ChampionId = 22 },
                    new LoLGameParticipant { Puuid = "ally", TeamId = 100, ChampionId = 1 },
                    new LoLGameParticipant { Puuid = "enemy", TeamId = 200, ChampionId = 86 },
                },
                LeagueOfLegendsGameTeams = new List<LoLGameTeam>
                {
                    new LoLGameTeam { TeamId = 100, BannedChampionIds = "350,240" },
                    new LoLGameTeam { TeamId = 200, BannedChampionIds = "17" },
                },
            };

            var draft = PokelolGameNormalizer.Normalize(game, "me", new List<LoLGameTimelineEvent>())!;
            Assert.Equal(new[] { "240", "350" }, draft.TeamBans.Order());
            Assert.Equal(new[] { "17" }, draft.EnemyBans);
            Assert.Equal(new[] { "1", "86" }, draft.Taken.Order());

            game.QueueId = 430;
            Assert.Equal(new[] { "1" }, PokelolGameNormalizer.Normalize(game, "me", new List<LoLGameTimelineEvent>())!.Taken);
        }
    }
}
