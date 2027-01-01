// <copyright file="PokelolGameRecord.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A game recorded by a run, whether it counted or not.
    /// </summary>
    public class PokelolGameRecord
    {
        /// <summary>
        /// Gets or sets the game number within the run.
        /// </summary>
        public int No { get; set; }

        /// <summary>
        /// Gets or sets Riot's numeric game ID (the deterministic draws are seeded on it).
        /// </summary>
        public string GameId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the match-v5 ID, for the link to the match page.
        /// </summary>
        public string MatchId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the game ended.
        /// </summary>
        public DateTime EndedOn { get; set; }

        /// <summary>
        /// Gets or sets the game duration, in seconds.
        /// </summary>
        public int Duration { get; set; }

        /// <summary>
        /// Gets or sets the queue.
        /// </summary>
        public int? QueueId { get; set; }

        /// <summary>
        /// Gets or sets the champion played (numeric key).
        /// </summary>
        public string ChampionKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion played (Data Dragon ID).
        /// </summary>
        public string? ChampionId { get; set; }

        /// <summary>
        /// Gets or sets the champion played (name).
        /// </summary>
        public string ChampionName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the run champion that played it, when the game counted.
        /// </summary>
        public string? Uid { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game counted for the run.
        /// </summary>
        public bool Valid { get; set; } = true;

        /// <summary>
        /// Gets or sets why no champion of the team could be played, on a game that counted all the same with another one (from
        /// rules version 6): it brings everything but levels, and costs nobody health points. Null on any other game.
        /// </summary>
        public string? OffTeam { get; set; }

        /// <summary>
        /// Gets or sets why it did not count.
        /// </summary>
        public string? InvalidReason { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game was won.
        /// </summary>
        public bool Win { get; set; }

        /// <summary>
        /// Gets or sets the kills.
        /// </summary>
        public int Kills { get; set; }

        /// <summary>
        /// Gets or sets the deaths.
        /// </summary>
        public int Deaths { get; set; }

        /// <summary>
        /// Gets or sets the assists.
        /// </summary>
        public int Assists { get; set; }

        /// <summary>
        /// Gets or sets the creep score.
        /// </summary>
        public int Cs { get; set; }

        /// <summary>
        /// Gets or sets the damage dealt to champions.
        /// </summary>
        public long Damage { get; set; }

        /// <summary>
        /// Gets or sets the vision score.
        /// </summary>
        public int Vision { get; set; }

        /// <summary>
        /// Gets or sets the items at the end of the game.
        /// </summary>
        public List<int> Items { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the runes.
        /// </summary>
        public PokelolRunePage? Perks { get; set; }

        /// <summary>
        /// Gets or sets the position played.
        /// </summary>
        public string? Position { get; set; }

        /// <summary>
        /// Gets or sets the enemies.
        /// </summary>
        public List<PokelolEnemy> Enemies { get; set; } = new List<PokelolEnemy>();

        /// <summary>
        /// Gets or sets the lane opponent.
        /// </summary>
        public PokelolChampionRef? Opponent { get; set; }

        /// <summary>
        /// Gets or sets the enemy that killed the player most.
        /// </summary>
        public PokelolChampionRef? Killer { get; set; }

        /// <summary>
        /// Gets or sets the LP (or virtual points) won or lost.
        /// </summary>
        public int? LpDelta { get; set; }

        /// <summary>
        /// Gets or sets the rank after the game.
        /// </summary>
        public PokelolRank? RankAfter { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game's LP are still awaited: the game counted as soon as it was
        /// imported, its LP, the rank and what they bring (rounds, badges, Challenger) follow once Riot gives them.
        /// </summary>
        public bool LpPending { get; set; }

        /// <summary>
        /// Gets or sets the absolute LP after the game.
        /// </summary>
        public int? AbsAfter { get; set; }

        /// <summary>
        /// Gets or sets the tier reached when the game climbed one.
        /// </summary>
        public string? RankUp { get; set; }

        /// <summary>
        /// Gets or sets the simulated MMR after the game (normal games).
        /// </summary>
        public int? MmrAfter { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game was a capture game.
        /// </summary>
        public bool Capture { get; set; }

        /// <summary>
        /// Gets or sets what the capture gave: wheel, lost, postponed or none.
        /// </summary>
        public string? CaptureResult { get; set; }

        /// <summary>
        /// Gets or sets the build check.
        /// </summary>
        public PokelolBuildCheck? BuildCheck { get; set; }

        /// <summary>
        /// Gets or sets the penalty applied: none or noReward.
        /// </summary>
        public string? BuildPenalty { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game was one of the run's placement games.
        /// </summary>
        public bool Placement { get; set; }

        /// <summary>
        /// Gets or sets the win streak after the game.
        /// </summary>
        public int Streak { get; set; }

        /// <summary>
        /// Gets or sets the streak bonus earned.
        /// </summary>
        public string? StreakBonus { get; set; }

        /// <summary>
        /// Gets or sets the gold earned.
        /// </summary>
        public int Gold { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the champion fell.
        /// </summary>
        public bool Died { get; set; }

        /// <summary>
        /// Gets or sets the champions dropped on kills.
        /// </summary>
        public List<PokelolDrop> Drops { get; set; } = new List<PokelolDrop>();

        /// <summary>
        /// Gets or sets the level reached, when the game gave one.
        /// </summary>
        public int? LevelUp { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game, a defeat, gave half a level (rules version 6): with
        /// <see cref="LevelUp"/>, the half that completed a level.
        /// </summary>
        public bool HalfLevel { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the player was the game's MVP.
        /// </summary>
        public bool Mvp { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the player was the best of the losing team.
        /// </summary>
        public bool Ace { get; set; }

        /// <summary>
        /// Gets or sets what the game was worth beyond its result, and whether its objective was met.
        /// </summary>
        public PokelolGameEvent? Event { get; set; }

        /// <summary>
        /// Gets or sets the levels the game earned.
        /// </summary>
        public int Xp { get; set; }

        /// <summary>
        /// Gets or sets the archetype the champion insisted on, when it was played at the affinity limit.
        /// </summary>
        public string? Whim { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the champion spent its second life in this game.
        /// </summary>
        public bool Devolved { get; set; }

        /// <summary>
        /// Gets or sets what Team Rocket did as this game ended: `theft` (it struck on the way to the next one) or `rescue`
        /// (the champions stolen came back); null otherwise.
        /// </summary>
        public string? Rocket { get; set; }

        /// <summary>
        /// Gets or sets what the game cost the champion played in health points; null before rules version 6.
        /// </summary>
        public PokelolWounds? Wounds { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game was lost by surrendering: its deaths cost more (from rules version 6).
        /// </summary>
        public bool Surrender { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game was lost with a teammate AFK: its deaths cost no more than in a win
        /// (from rules version 6).
        /// </summary>
        public bool AfkTeammate { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the team reached a Pokémon Center after this game.
        /// </summary>
        public bool Center { get; set; }

        /// <summary>
        /// Gets or sets what the daycare did after this game: open (the team reached one) or back (it gave its champions back,
        /// with an egg); null without one.
        /// </summary>
        public string? Daycare { get; set; }

        /// <summary>
        /// Gets or sets the swaps a trapped PC made after this game, in French; null without a trap.
        /// </summary>
        public string? PcTrap { get; set; }

        /// <summary>
        /// Gets or sets the weather the game was played under; null under a clear sky.
        /// </summary>
        public string? Weather { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a game under the fog was played in autofill, as the desktop app read it from
        /// the lobby; null when nobody could tell: the player is trusted.
        /// </summary>
        public bool? Autofill { get; set; }

        /// <summary>
        /// Gets or sets what the weather did to the champion played because of its region, null for nothing.
        /// </summary>
        public PokelolRegionEffect? Region { get; set; }

        /// <summary>
        /// Gets or sets the path the game was played on, null on the main road.
        /// </summary>
        public string? Path { get; set; }

        /// <summary>
        /// Gets or sets the challenge of the wild monster met, null without one.
        /// </summary>
        public PokelolTrial? Trial { get; set; }

        /// <summary>
        /// Gets or sets the item the champion played held.
        /// </summary>
        public string? Held { get; set; }

        /// <summary>
        /// Gets or sets the nemesis, when it was among the enemies.
        /// </summary>
        public PokelolNemesisGame? Nemesis { get; set; }

        /// <summary>
        /// Gets or sets the two paths of the crossroads the game led to, the left one first; null without one.
        /// </summary>
        public List<string>? Fork { get; set; }

        /// <summary>
        /// Gets or sets what the game led to: crossroads, merchant, or both.
        /// </summary>
        public List<string> Arrives { get; set; } = new List<string>();
    }
}
