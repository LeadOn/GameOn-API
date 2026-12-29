// <copyright file="PokelolWeather.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;

    /// <summary>
    /// The weather over the next games of a run (from rules version 6).
    /// </summary>
    public class PokelolWeather
    {
        /// <summary>
        /// Gets or sets the weather: sun, rain, fog, storm, snow or blizzard.
        /// </summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many games that count it still lasts.
        /// </summary>
        public int Left { get; set; }

        /// <summary>
        /// Gets or sets when it was announced: a game already launched then is not played under it.
        /// </summary>
        public DateTime On { get; set; }
    }
}
