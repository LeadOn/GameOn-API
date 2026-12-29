// <copyright file="PokelolDaycare.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The daycare the team reached (rules version 6): open until the next game, or keeping the two champions left there.
    /// </summary>
    public class PokelolDaycare
    {
        /// <summary>
        /// Gets or sets when it opened, then when the champions were left (UTC).
        /// </summary>
        public DateTime On { get; set; }

        /// <summary>
        /// Gets or sets the champions left: they keep their place in the team, with the status `daycare`. Empty while it is open.
        /// </summary>
        public List<string> Uids { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the games that count left before they come back.
        /// </summary>
        public int Left { get; set; }

        /// <summary>
        /// Gets or sets the egg they come back with; null while it is open.
        /// </summary>
        public PokelolEgg? Egg { get; set; }
    }
}
