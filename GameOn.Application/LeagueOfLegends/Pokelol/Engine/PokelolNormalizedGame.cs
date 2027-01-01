// <copyright file="PokelolNormalizedGame.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <summary>
    /// A finished game, in the shape the rule engine applies.
    /// </summary>
    public class PokelolNormalizedGame
    {
        /// <summary>
        /// Gets or sets Riot's numeric game ID.
        /// </summary>
        public string GameId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the match-v5 ID.
        /// </summary>
        public string MatchId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the queue.
        /// </summary>
        public int? QueueId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game was a remake (early surrender, or under five minutes).
        /// </summary>
        public bool Remake { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the player's team lost by surrendering.
        /// </summary>
        public bool Surrender { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the player's team lost with one of their teammates AFK, as Riot tells it.
        /// </summary>
        public bool AfkTeammate { get; set; }

        /// <summary>
        /// Gets or sets when the game ended.
        /// </summary>
        public DateTime EndedOn { get; set; }

        /// <summary>
        /// Gets or sets the duration, in seconds.
        /// </summary>
        public int Duration { get; set; }

        /// <summary>
        /// Gets or sets the run's player.
        /// </summary>
        public PokelolNormalizedPlayer Me { get; set; } = new PokelolNormalizedPlayer();

        /// <summary>
        /// Gets or sets the enemies.
        /// </summary>
        public List<PokelolNormalizedEnemy> Enemies { get; set; } = new List<PokelolNormalizedEnemy>();

        /// <summary>
        /// Gets or sets the keys of the champions the other side banned, empty when unknown.
        /// </summary>
        public HashSet<string> EnemyBans { get; set; } = new HashSet<string>();

        /// <summary>
        /// Gets or sets the keys of the champions the player's side banned, the player's own ban among them, empty when unknown.
        /// </summary>
        public HashSet<string> TeamBans { get; set; } = new HashSet<string>();

        /// <summary>
        /// Gets or sets the keys of the champions the player could not pick because someone else played them.
        /// </summary>
        public HashSet<string> Taken { get; set; } = new HashSet<string>();

        /// <summary>
        /// Gets or sets the LP won or lost, when the API could pin them on this game.
        /// </summary>
        public int? LpDelta { get; set; }

        /// <summary>
        /// Gets or sets the rank after the game, when known.
        /// </summary>
        public PokelolRank? RankAfter { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the LP are not known yet: the game counts now, they are settled later
        /// (<see cref="PokelolEngine.SettleLp"/>). Ranked runs only: the virtual points of the others are the engine's.
        /// </summary>
        public bool LpPending { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a ranked season reset occurred between the run's previous rank and
        /// this game: <see cref="RankAfter"/> replaces the run's rank without subtracting the previous season's LP.
        /// </summary>
        public bool SeasonReset { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the player was the game's MVP.
        /// </summary>
        public bool Mvp { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the player was the best of the losing team.
        /// </summary>
        public bool Ace { get; set; }

        /// <summary>
        /// Gets or sets the dragons the player's team took (four make the soul).
        /// </summary>
        public int TeamDragons { get; set; }

        /// <summary>
        /// Gets or sets the barons the player's team took.
        /// </summary>
        public int TeamBarons { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the player's team drew first blood.
        /// </summary>
        public bool TeamFirstBlood { get; set; }
    }
}
