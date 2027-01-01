// <copyright file="PokelolNemesis.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// The enemy champion who killed the player the most over a run (from rules version 6).
    /// </summary>
    public class PokelolNemesis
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
        /// Gets or sets how many times it killed the player since it was last avenged.
        /// </summary>
        public int Kills { get; set; }
    }
}
