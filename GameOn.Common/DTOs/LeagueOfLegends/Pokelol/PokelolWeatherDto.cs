// <copyright file="PokelolWeatherDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// The weather over a run's next games, and what it does.
    /// </summary>
    public class PokelolWeatherDto : PokelolWeather
    {
        /// <summary>
        /// Gets or sets what it does, in French.
        /// </summary>
        public string Effect { get; set; } = string.Empty;
    }
}
