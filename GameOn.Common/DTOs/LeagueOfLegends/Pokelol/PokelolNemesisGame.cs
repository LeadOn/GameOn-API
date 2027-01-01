// <copyright file="PokelolNemesisGame.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// The nemesis met in a game.
    /// </summary>
    public class PokelolNemesisGame
    {
        /// <summary>
        /// Gets or sets the champion key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Data Dragon ID.
        /// </summary>
        public string? Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether it killed the player: the first of those deaths is a critical hit.
        /// </summary>
        public bool Struck { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether it was killed in a game won: its count starts again from zero.
        /// </summary>
        public bool Avenged { get; set; }

        /// <summary>
        /// Gets or sets the gold the revenge paid.
        /// </summary>
        public int Gold { get; set; }
    }
}
