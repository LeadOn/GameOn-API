// <copyright file="PokelolPokedexRunDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;

    /// <summary>
    /// A champion's life in one run.
    /// </summary>
    public class PokelolPokedexRunDto
    {
        /// <summary>
        /// Gets or sets the run.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets the run number.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the queue.
        /// </summary>
        public string Mode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion in that run.
        /// </summary>
        public string Uid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets its nickname, empty without one.
        /// </summary>
        public string Nickname { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how it came: starter, wheel, kill, egg or trade.
        /// </summary>
        public string How { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets what became of it.
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets its level.
        /// </summary>
        public int Level { get; set; }

        /// <summary>
        /// Gets or sets how many times it evolved.
        /// </summary>
        public int Stage { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether it is a shiny.
        /// </summary>
        public bool Shiny { get; set; }

        /// <summary>
        /// Gets or sets the games played with it.
        /// </summary>
        public int Games { get; set; }

        /// <summary>
        /// Gets or sets the games won.
        /// </summary>
        public int Wins { get; set; }

        /// <summary>
        /// Gets or sets when it came.
        /// </summary>
        public DateTime ObtainedOn { get; set; }

        /// <summary>
        /// Gets or sets when it fell.
        /// </summary>
        public DateTime? DiedOn { get; set; }

        /// <summary>
        /// Gets or sets what its grave says.
        /// </summary>
        public string? Epitaph { get; set; }
    }
}
