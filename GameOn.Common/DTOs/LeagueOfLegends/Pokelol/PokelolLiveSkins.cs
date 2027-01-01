// <copyright file="PokelolLiveSkins.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// What only the client tells of the game in progress: the skins the enemies wear (a kill drop takes its victim's), the
    /// champion a ball was thrown at, whether the player queued in autofill, and the champion they banned.
    /// </summary>
    public class PokelolLiveSkins
    {
        /// <summary>
        /// Gets or sets the Riot game ID.
        /// </summary>
        public string GameId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the skin number by numeric champion key.
        /// </summary>
        public Dictionary<string, int> Skins { get; set; } = new Dictionary<string, int>();

        /// <summary>
        /// Gets or sets the champion an armed Poké Ball captures in this game: the first one not in the run seen killed.
        /// </summary>
        public string? BallKey { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game is played in autofill, asked under the fog only; null when unknown.
        /// </summary>
        public bool? Autofill { get; set; }

        /// <summary>
        /// Gets or sets the key of the champion the player banned, "0" for none; null when unknown.
        /// </summary>
        public string? OwnBan { get; set; }
    }
}
