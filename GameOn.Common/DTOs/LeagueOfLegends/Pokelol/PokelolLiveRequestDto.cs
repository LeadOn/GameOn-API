// <copyright file="PokelolLiveRequestDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A game in progress, as the local bridge reads it from the League client.
    /// </summary>
    public class PokelolLiveRequestDto
    {
        /// <summary>
        /// Gets or sets Riot's numeric game ID.
        /// </summary>
        public string GameId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion the player is playing (Data Dragon ID).
        /// </summary>
        public string ChampionId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the game time, in seconds.
        /// </summary>
        public int GameTime { get; set; }

        /// <summary>
        /// Gets or sets the items the player holds right now (Live Client Data). Null from an app that does not
        /// send them: nothing is checked during the game then.
        /// </summary>
        public List<int>? Items { get; set; }

        /// <summary>
        /// Gets or sets the queue of the game in progress, when the client tells it.
        /// </summary>
        public int? QueueId { get; set; }

        /// <summary>
        /// Gets or sets the enemies.
        /// </summary>
        public List<PokelolLiveEnemyDto> Enemies { get; set; } = new List<PokelolLiveEnemyDto>();
    }
}
