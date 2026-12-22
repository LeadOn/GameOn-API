// <copyright file="PokelolOpening.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using System.Globalization;

    /// <summary>
    /// Whether PokeLoL is open, and since when. One setting holds both on purpose: opening it
    /// again without a date would make every run take, at once, all the games played while it was closed.
    /// </summary>
    public static class PokelolOpening
    {
        /// <summary>
        /// The environment variable: an ISO 8601 date, read as UTC without an offset. Absent or unreadable: closed.
        /// </summary>
        public const string Variable = "POKELOL_OPEN_SINCE";

        /// <summary>
        /// Reads the setting of this instance.
        /// </summary>
        /// <returns>When it opened or will open (UTC), or null when it is closed.</returns>
        public static DateTime? OpenSince()
            => Parse(Environment.GetEnvironmentVariable(Variable));

        /// <summary>
        /// Reads a value of the setting.
        /// </summary>
        /// <param name="value">The variable's value.</param>
        /// <returns>The date (UTC), or null when there is none: anything unreadable closes rather than opens.</returns>
        public static DateTime? Parse(string? value)
            => DateTimeOffset.TryParse(value?.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date) ? date.UtcDateTime : null;

        /// <summary>
        /// Whether it is open: a date still ahead opens it when it comes.
        /// </summary>
        /// <param name="openSince">The setting.</param>
        /// <param name="now">Current date (UTC).</param>
        /// <returns>True when open.</returns>
        public static bool IsOpen(DateTime? openSince, DateTime now)
            => openSince is not null && openSince <= now;

        /// <summary>
        /// The date a game must have ended after to count for a run: the latest of the run's start, the day it was taken
        /// back, the opening and the day its player was given access.
        /// </summary>
        /// <param name="startedOn">When the run started.</param>
        /// <param name="activeSince">When the run was last taken back, if it was ever set aside.</param>
        /// <param name="openSince">The setting.</param>
        /// <param name="accessSince">When the run's player was given access (<see cref="Domain.Player.PokelolAccessSince"/>).</param>
        /// <returns>The date (UTC).</returns>
        public static DateTime GamesSince(DateTime startedOn, DateTime? activeSince, DateTime? openSince, DateTime? accessSince)
            => new[] { startedOn, activeSince ?? startedOn, openSince ?? startedOn, accessSince ?? startedOn }.Max();
    }
}
