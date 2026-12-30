// <copyright file="PokelolRocket.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Team Rocket's theft under way. How long it lasts is not in here: the player is not told.
    /// </summary>
    public class PokelolRocket
    {
        /// <summary>
        /// Gets or sets the champions stolen: they keep their place in the team, with the status `stolen`.
        /// </summary>
        public List<string> Uids { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the valid game count when it struck, or when a rescue last failed.
        /// </summary>
        public int Since { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the next game is the rescue: won, it brings the champions back (rules version 6).
        /// </summary>
        public bool Rescue { get; set; }

        /// <summary>
        /// Gets or sets the game after which it struck.
        /// </summary>
        public int GameNo { get; set; }

        /// <summary>
        /// Gets or sets when it struck (UTC).
        /// </summary>
        public DateTime On { get; set; }
    }
}
