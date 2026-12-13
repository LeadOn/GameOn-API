// <copyright file="LoLGame.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// LoLGame class.
    /// </summary>
    public class LoLGame
    {
        /// <summary>
        /// Length of the match_id column, here and in every table of a game.
        /// </summary>
        public const int MatchIdMaxLength = 100;

        /// <summary>
        /// Length of the end_of_game_result column.
        /// </summary>
        public const int EndOfGameResultMaxLength = 100;

        /// <summary>
        /// Length of the game_version column.
        /// </summary>
        public const int GameVersionMaxLength = 100;

        /// <summary>
        /// Gets or sets Match ID.
        /// </summary>
        public long? GameId { get; set; }

        /// <summary>
        /// Gets or sets Match ID.
        /// </summary>
        public string MatchId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets End of Game Result.
        /// </summary>
        public string? EndOfGameResult { get; set; }

        /// <summary>
        /// Gets or sets game version.
        /// </summary>
        public string? GameVersion { get; set; }

        /// <summary>
        /// Gets or sets Retrieved on Date.
        /// </summary>
        public DateTime RetrievedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets Game start DateTime.
        /// </summary>
        public DateTime GameStart { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets Game end DateTime.
        /// </summary>
        public DateTime GameEnd { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets Winning team ID.
        /// </summary>
        public int? WinningTeamId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game ended in an early surrender for all participants (remake).
        /// </summary>
        public bool IsRemake { get; set; }

        /// <summary>
        /// Gets or sets Queue ID (FK to <see cref="LoLQueue"/>).
        /// </summary>
        public int? QueueId { get; set; }

        /// <summary>
        /// Gets or sets Queue.
        /// </summary>
        public virtual LoLQueue? Queue { get; set; }

        /// <summary>
        /// Gets or sets the timeline frame interval (in ms).
        /// </summary>
        public long? FrameInterval { get; set; }

        /// <summary>
        /// Gets or sets the MVP participant ID (highest <see cref="LoLGameParticipantStat.Rating"/> in the
        /// winning team). Null if the game has no winning team, is a remake, or ratings aren't computable.
        /// </summary>
        public int? MvpParticipantId { get; set; }

        /// <summary>
        /// Gets or sets the ACE participant ID (highest <see cref="LoLGameParticipantStat.Rating"/> in the
        /// losing team). Null if the game has no winning team, is a remake, or ratings aren't computable.
        /// </summary>
        public int? AceParticipantId { get; set; }

        /// <summary>
        /// Gets or sets League of Legends Game Participants.
        /// </summary>
        public virtual List<LoLGameParticipant> LeagueOfLegendsGameParticipants { get; set; } = null!;

        /// <summary>
        /// Gets or sets League of Legends Timeline Frames.
        /// </summary>
        public virtual List<LoLGameTimelineFrame> LoLGameTimelineFrames { get; set; } = null!;

        /// <summary>
        /// Gets or sets the per-team objective counters (towers, dragons, heralds, barons...), mirrored
        /// as-is from Riot's match-v5 <c>teams[]</c> payload.
        /// </summary>
        public virtual List<LoLGameTeam> LeagueOfLegendsGameTeams { get; set; } = null!;
    }
}