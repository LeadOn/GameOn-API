// <copyright file="PokelolMateChampionDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// A champion of another run's team, as shown in a shared game.
    /// </summary>
    public class PokelolMateChampionDto
    {
        /// <summary>
        /// Gets or sets the Data Dragon ID.
        /// </summary>
        public string ChampionId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the nickname.
        /// </summary>
        public string Nickname { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the skin number.
        /// </summary>
        public int SkinNum { get; set; }

        /// <summary>
        /// Gets or sets the level.
        /// </summary>
        public int Level { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether it is halfway to the next level.
        /// </summary>
        public bool HalfLevel { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the champion is shiny.
        /// </summary>
        public bool Shiny { get; set; }
    }
}
