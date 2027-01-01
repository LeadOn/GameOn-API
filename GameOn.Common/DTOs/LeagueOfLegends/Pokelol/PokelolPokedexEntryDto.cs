// <copyright file="PokelolPokedexEntryDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// What a player did with a champion over all their runs.
    /// </summary>
    public class PokelolPokedexEntryDto
    {
        /// <summary>
        /// Gets or sets the champion key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many times it was obtained.
        /// </summary>
        public int Captures { get; set; }

        /// <summary>
        /// Gets or sets the best level it reached.
        /// </summary>
        public int Level { get; set; }

        /// <summary>
        /// Gets or sets the furthest it evolved.
        /// </summary>
        public int Stage { get; set; }

        /// <summary>
        /// Gets or sets how many of them were shinies.
        /// </summary>
        public int Shinies { get; set; }

        /// <summary>
        /// Gets or sets how many times it was lost for good.
        /// </summary>
        public int Deaths { get; set; }

        /// <summary>
        /// Gets or sets the games played with it.
        /// </summary>
        public int Games { get; set; }

        /// <summary>
        /// Gets or sets the games won.
        /// </summary>
        public int Wins { get; set; }

        /// <summary>
        /// Gets or sets the games it was the MVP of.
        /// </summary>
        public int Mvps { get; set; }

        /// <summary>
        /// Gets or sets the skins it was seen in, base skin excluded.
        /// </summary>
        public List<PokelolPokedexSkinDto> Skins { get; set; } = new List<PokelolPokedexSkinDto>();

        /// <summary>
        /// Gets or sets its lives, latest first.
        /// </summary>
        public List<PokelolPokedexRunDto> Runs { get; set; } = new List<PokelolPokedexRunDto>();
    }
}
