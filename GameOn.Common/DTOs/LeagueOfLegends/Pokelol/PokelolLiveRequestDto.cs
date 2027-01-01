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
        /// Gets or sets the position the player holds (`UTILITY` for support), when the live client tells it (desktop
        /// app 1.3.0). Without it, assists roll for no drop during the game; the end of the game reads Riot's position.
        /// </summary>
        public string? Position { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the player queued in autofill, or was autofilled, as the desktop app read it
        /// from the lobby and the champion select; null unless it saw both for sure.
        /// </summary>
        public bool? Autofill { get; set; }

        /// <summary>
        /// Gets or sets the champions (Riot IDs) banned by the other side, or picked by someone else, as the desktop app read them in
        /// the champion select; null unless it saw it. The end of the game reads them from Riot.
        /// </summary>
        public List<int>? Unavailable { get; set; }

        /// <summary>
        /// Gets or sets the champions (Riot IDs) the player's side banned, the player's own ban among them; null as
        /// <see cref="Unavailable"/>.
        /// </summary>
        public List<int>? TeamBans { get; set; }

        /// <summary>
        /// Gets or sets the champion (Riot ID) the player banned, 0 for none, which only the champion select tells (desktop app
        /// 1.5.3); null when unknown.
        /// </summary>
        public int? OwnBan { get; set; }

        /// <summary>
        /// Gets or sets the enemies.
        /// </summary>
        public List<PokelolLiveEnemyDto> Enemies { get; set; } = new List<PokelolLiveEnemyDto>();
    }
}
