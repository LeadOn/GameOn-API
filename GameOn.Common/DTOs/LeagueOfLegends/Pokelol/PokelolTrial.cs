// <copyright file="PokelolTrial.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// The wild monster of one game on the path to the Pokémon Center, and its challenge.
    /// </summary>
    public class PokelolTrial
    {
        /// <summary>
        /// Gets or sets the monster: gromp, wolves or krugs.
        /// </summary>
        public string Monster { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets what the challenge asks for: deaths, kp, takedowns, structure or vision.
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets its threshold.
        /// </summary>
        public int N { get; set; }

        /// <summary>
        /// Gets or sets the challenge, in French.
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the health points the champion played loses when it is missed.
        /// </summary>
        public int Hp { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether it was met; null until its game is played.
        /// </summary>
        public bool? Done { get; set; }
    }
}
