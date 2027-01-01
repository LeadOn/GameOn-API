// <copyright file="PokelolLiveStatusDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What a game in progress means for the run: whether it counts, and the drops already earned.
    /// </summary>
    public class PokelolLiveStatusDto
    {
        /// <summary>
        /// Gets or sets a value indicating whether the game counts for the run.
        /// </summary>
        public bool Counts { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game counts without a champion of the team, none of them having been
        /// playable: no level, and no build to follow.
        /// </summary>
        public bool OffTeam { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game is a capture game.
        /// </summary>
        public bool Capture { get; set; }

        /// <summary>
        /// Gets or sets why it does not count.
        /// </summary>
        public string? Reason { get; set; }

        /// <summary>
        /// Gets or sets the champions a kill already dropped (they join on a win).
        /// </summary>
        public List<PokelolChampionRef> Drops { get; set; } = new List<PokelolChampionRef>();

        /// <summary>
        /// Gets or sets a value indicating whether drops join even on a loss.
        /// </summary>
        public bool DropOnDefeat { get; set; }

        /// <summary>
        /// Gets or sets what the game is worth beyond its result.
        /// </summary>
        public PokelolGameEvent? Event { get; set; }

        /// <summary>
        /// Gets or sets the items to change, when the player holds items outside the build (desktop app only).
        /// </summary>
        public PokelolLiveItemWarning? ItemWarning { get; set; }

        /// <summary>
        /// Gets or sets what the champion played must follow, when the game counts (the desktop app's overlay).
        /// </summary>
        public PokelolLiveBuild? Build { get; set; }

        /// <summary>
        /// Gets or sets the Data Dragon version of the ids above, for their icons.
        /// </summary>
        public string? Version { get; set; }

        /// <summary>
        /// Gets or sets the nemesis, when it is among the enemies.
        /// </summary>
        public PokelolNemesis? Nemesis { get; set; }
    }
}
