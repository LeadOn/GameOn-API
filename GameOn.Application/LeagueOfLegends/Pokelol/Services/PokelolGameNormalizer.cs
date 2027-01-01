// <copyright file="PokelolGameNormalizer.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Domain;

    /// <summary>
    /// Turns a game stored by GameOn! into the normalised game the PokeLoL engine applies.
    /// </summary>
    public static class PokelolGameNormalizer
    {
        /// <summary>
        /// Below this, a game is a remake whatever Riot says: neither a win nor a loss.
        /// </summary>
        public const int RemakeSeconds = 300;

        /// <summary>
        /// Riot's numeric game ID, the identity the engine keys games on: the stored one, or the number in the match ID.
        /// </summary>
        /// <param name="game">Game.</param>
        /// <returns>The game ID.</returns>
        public static string GameIdOf(LoLGame game)
        {
            if (game.GameId is not null && game.GameId > 0)
            {
                return game.GameId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            var cut = game.MatchId.LastIndexOf('_');
            return cut >= 0 ? game.MatchId.Substring(cut + 1) : game.MatchId;
        }

        /// <summary>
        /// Whether a game is a remake for a participant.
        /// </summary>
        /// <param name="game">Game.</param>
        /// <param name="me">Participant.</param>
        /// <returns>True for a remake.</returns>
        public static bool IsRemake(LoLGame game, LoLGameParticipant me)
        {
            var duration = DurationOf(game, me);
            return game.IsRemake || me.GameEndedInEarlySurrender || (duration > 0 && duration < RemakeSeconds);
        }

        /// <summary>
        /// Normalises a game for the player whose PUUID is given.
        /// </summary>
        /// <param name="game">Game, with its ten participants and their stats loaded.</param>
        /// <param name="puuid">The player's PUUID.</param>
        /// <param name="kills">The game's CHAMPION_KILL events, with their assists loaded.</param>
        /// <returns>The normalised game, or null when the player is not in it.</returns>
        public static PokelolNormalizedGame? Normalize(LoLGame game, string puuid, IReadOnlyList<LoLGameTimelineEvent> kills)
        {
            var participants = game.LeagueOfLegendsGameParticipants ?? new List<LoLGameParticipant>();
            var me = participants.FirstOrDefault(p => p.Puuid == puuid);
            if (me is null)
            {
                return null;
            }

            var enemies = participants
                .Where(p => p.TeamId != me.TeamId)
                .Select(p => new PokelolNormalizedEnemy
                {
                    ChampionKey = PokelolRuleBook.KeyOf(p.ChampionId),
                    Items = ItemsOf(p),
                    Perks = PerksOf(p),
                    Position = string.IsNullOrEmpty(p.TeamPosition) ? null : p.TeamPosition,
                    KillsByMe = kills.Count(k => k.KillerPUUID == puuid && k.VictimPUUID == p.Puuid),
                    FirstKillAt = kills.Where(k => k.KillerPUUID == puuid && k.VictimPUUID == p.Puuid).Select(k => (int?)k.Timestamp).Min(),
                    AssistsByMe = kills.Count(k => k.VictimPUUID == p.Puuid && (k.LoLGameTimelineEventAssists ?? new List<LoLGameTimelineEventAssist>()).Any(a => a.ParticipantPUUID == puuid)),
                    KilledMe = kills.Count(k => k.KillerPUUID == p.Puuid && k.VictimPUUID == puuid),
                })
                .ToList();

            var duration = DurationOf(game, me);
            var teams = game.LeagueOfLegendsGameTeams ?? new List<LoLGameTeam>();
            var team = teams.FirstOrDefault(t => t.TeamId == me.TeamId);
            return new PokelolNormalizedGame
            {
                GameId = GameIdOf(game),
                MatchId = game.MatchId,
                QueueId = game.QueueId,
                Remake = IsRemake(game, me),
                Surrender = me.GameEndedInSurrender && !me.Win,
                AfkTeammate = me.Challenges?.HadAfkTeammate > 0 && !me.Win,
                EndedOn = game.GameEnd,
                Duration = duration,
                Me = new PokelolNormalizedPlayer
                {
                    ChampionKey = PokelolRuleBook.KeyOf(me.ChampionId),
                    Win = me.Win,
                    Kills = me.Kills,
                    Deaths = me.Deaths,
                    Assists = me.Assists,
                    Cs = me.Stats?.CreepScore ?? 0,
                    Damage = me.Stats?.DamageDealtToChampions ?? 0,
                    Vision = me.VisionScore,
                    Items = ItemsOf(me),
                    Perks = PerksOf(me),
                    Position = string.IsNullOrEmpty(me.TeamPosition) ? null : me.TeamPosition,
                    KillParticipation = me.Stats?.KillParticipationPercent ?? 0,
                    Objectives = me.Challenges is { } done ? done.DragonTakedowns + done.RiftHeraldTakedowns + done.BaronTakedowns + done.TurretTakedowns : null,
                },
                Enemies = enemies,
                EnemyBans = BansOf(teams.Where(t => t.TeamId != me.TeamId)),
                TeamBans = BansOf(teams.Where(t => t.TeamId == me.TeamId)),
                Taken = participants
                    .Where(p => p != me && (p.TeamId == me.TeamId || PokelolRuleBook.IsDraft(game.QueueId)))
                    .Select(p => PokelolRuleBook.KeyOf(p.ChampionId))
                    .ToHashSet(),
                TeamDragons = team?.DragonKills ?? 0,
                TeamBarons = team?.BaronKills ?? 0,
                TeamFirstBlood = team?.FirstBlood ?? false,
                Mvp = game.MvpParticipantId is not null && game.MvpParticipantId == me.Id,
                Ace = game.AceParticipantId is not null && game.AceParticipantId == me.Id,
            };
        }

        private static HashSet<string> BansOf(IEnumerable<LoLGameTeam> teams) => teams.SelectMany(t => Split(t.BannedChampionIds)).Select(PokelolRuleBook.KeyOf).ToHashSet();

        private static int DurationOf(LoLGame game, LoLGameParticipant me)
        {
            if (me.Stats is not null && me.Stats.GameDurationSeconds > 0)
            {
                return me.Stats.GameDurationSeconds;
            }

            return Math.Max(0, (int)(game.GameEnd - game.GameStart).TotalSeconds);
        }

        private static List<int> ItemsOf(LoLGameParticipant p)
            => new[] { p.Item0, p.Item1, p.Item2, p.Item3, p.Item4, p.Item5, p.Item6, p.RoleBoundItem }.Where(x => x > 0).ToList();

        private static PokelolRunePage? PerksOf(LoLGameParticipant p)
        {
            if (p.PerkKeystone is null)
            {
                return null;
            }

            return new PokelolRunePage
            {
                Keystone = p.PerkKeystone,
                Primary = p.PerkPrimaryStyle,
                Sub = p.PerkSubStyle,
                Perks = Split(p.PerkIds),
                Shards = Split(p.StatPerkIds),
            };
        }

        private static List<int> Split(string? csv) => (csv ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => int.TryParse(x, out var n) ? n : 0)
            .Where(x => x > 0)
            .ToList();
    }
}
