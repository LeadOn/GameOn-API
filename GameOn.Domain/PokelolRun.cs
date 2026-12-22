// <copyright file="PokelolRun.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A PokeLoL run: a Pokémon-style survival challenge played on a player's League of Legends games.
    /// The run itself is a deep document (champions, games, wheels, eggs, journal) that the rule engine
    /// rewrites as a whole after each game or action, so it is stored as JSON. The columns beside it only
    /// carry what the crew-wide lists sort and filter on.
    /// </summary>
    public class PokelolRun
    {
        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the GameOn! player playing the run.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the run number, counted per player from 1.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the game mode the run counts: solo, flex or normal.
        /// </summary>
        public string Mode { get; set; } = "solo";

        /// <summary>
        /// Gets or sets the run status: starter, active, paused, parked, over or abandoned.
        /// </summary>
        public string Status { get; set; } = "starter";

        /// <summary>
        /// Gets or sets how many games the run survived (games that counted). The score runs are ranked on.
        /// </summary>
        public int Survived { get; set; }

        /// <summary>
        /// Gets or sets the run's average absolute LP over the games that counted, used to break survival ties.
        /// </summary>
        public int? AverageAbsoluteLp { get; set; }

        /// <summary>
        /// Gets or sets when the run was created (UTC).
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets when the starter was picked (UTC).
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets when the run ended (UTC).
        /// </summary>
        public DateTime? EndedOn { get; set; }

        /// <summary>
        /// Gets or sets when the run last changed (UTC).
        /// </summary>
        public DateTime UpdatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the run document, as the rule engine reads and writes it.
        /// </summary>
        public string State { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the run document as it stood before the last game applied, for a one-step undo.
        /// </summary>
        public string? UndoState { get; set; }

        /// <summary>
        /// Gets or sets when the run last looked for new games (UTC).
        /// </summary>
        public DateTime? LastSyncOn { get; set; }

        /// <summary>
        /// Gets or sets what the last synchronisation had to say, when it held a game back (waiting for its LP), in French.
        /// </summary>
        public string? SyncMessage { get; set; }

        /// <summary>
        /// Gets or sets the row version SQL Server bumps on every write. Runs are changed under an in-memory lock; this
        /// is the safety net behind it: a write made from a stale read is refused instead of silently overwriting.
        /// </summary>
        [JsonIgnore]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        /// <summary>
        /// Gets or sets the player.
        /// </summary>
        [JsonIgnore]
        public virtual Player Player { get; set; } = null!;
    }
}
