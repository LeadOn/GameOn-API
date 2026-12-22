// <copyright file="PokelolLiveSkins.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// The skins the enemies wore in the game in progress, as the local bridge read them: a kill drop takes its victim's.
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
    }
}
