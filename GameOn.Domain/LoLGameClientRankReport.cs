// <copyright file="LoLGameClientRankReport.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// LoLGameClientRankReport class. The rank reading on each side of one ranked game, as the League client
    /// of the player who played it read it (through the JungleDiff desktop app).
    /// </summary>
    /// <remarks>
    /// This is an input, not a result: <see cref="LoLGameParticipantRankChange"/> rows are still computed,
    /// and the calculator prefers a report to the snapshots when it holds together. It is keyed on
    /// (<see cref="MatchId"/>, <see cref="Puuid"/>) with no foreign key to the game on purpose: a report can
    /// arrive before match-v5 serves the game, and a match resync deletes and recreates the participants
    /// (taking their rank change along) without touching what the client said.
    /// </remarks>
    public class LoLGameClientRankReport
    {
        /// <summary>
        /// Gets or sets the report ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the match-v5 match ID (e.g. "EUW1_7212345678").
        /// </summary>
        public string MatchId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the PUUID of the account that played the game.
        /// </summary>
        public string Puuid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the GameOn! account that played the game (a main or a smurf).
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the GameOn! player who sent the report (the signed-in owner of the account).
        /// </summary>
        public int ReportedByPlayerId { get; set; }

        /// <summary>
        /// Gets or sets the league-v4 queue type (RANKED_SOLO_5x5 or RANKED_FLEX_SR).
        /// </summary>
        public string QueueType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the tier before the game (e.g. "GOLD").
        /// </summary>
        public string TierBefore { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the division before the game (e.g. "II").
        /// </summary>
        public string RankBefore { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the league points before the game.
        /// </summary>
        public int LeaguePointsBefore { get; set; }

        /// <summary>
        /// Gets or sets the wins counter before the game.
        /// </summary>
        public int WinsBefore { get; set; }

        /// <summary>
        /// Gets or sets the losses counter before the game.
        /// </summary>
        public int LossesBefore { get; set; }

        /// <summary>
        /// Gets or sets the tier after the game.
        /// </summary>
        public string TierAfter { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the division after the game.
        /// </summary>
        public string RankAfter { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the league points after the game.
        /// </summary>
        public int LeaguePointsAfter { get; set; }

        /// <summary>
        /// Gets or sets the wins counter after the game.
        /// </summary>
        public int WinsAfter { get; set; }

        /// <summary>
        /// Gets or sets the losses counter after the game.
        /// </summary>
        public int LossesAfter { get; set; }

        /// <summary>
        /// Gets or sets the date the report was last written.
        /// </summary>
        public DateTime ReportedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the account that played the game.
        /// </summary>
        [JsonIgnore]
        public virtual Player Player { get; set; } = null!;
    }
}
