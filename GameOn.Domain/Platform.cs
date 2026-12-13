// <copyright file="Platform.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Platform class.
    /// </summary>
    public class Platform
    {
        /// <summary>
        /// Length of the name column.
        /// </summary>
        public const int NameMaxLength = 50;

        /// <summary>
        /// Gets or sets platform ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets Platform name.
        /// </summary>
        public string Name { get; set; } = "Unknown";

        /// <summary>
        /// Gets or sets Games Played on that platform.
        /// </summary>
        [JsonIgnore]
        public virtual List<FifaGamePlayed>? GamesPlayed { get; set; }
    }
}