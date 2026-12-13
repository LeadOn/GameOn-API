// <copyright file="LoLQueueIds.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Services
{
    using System.Globalization;

    /// <summary>
    /// Reads the <c>queues</c> filter of the LoL read routes (<c>420,440</c>): a typo answers 400, not the 500 an
    /// unchecked <c>int.Parse</c> gave.
    /// </summary>
    public static class LoLQueueIds
    {
        /// <summary>
        /// What the routes answer when the filter cannot be read.
        /// </summary>
        public const string Problem = "queues must be comma-separated queue IDs, like 420,440.";

        /// <summary>
        /// Reads a comma-separated list of queue IDs.
        /// </summary>
        /// <param name="queues">The filter as sent; empty means every queue.</param>
        /// <param name="ids">The queue IDs, or null for every queue.</param>
        /// <returns>False when an entry is not a queue ID.</returns>
        public static bool TryParse(string? queues, out List<int>? ids)
        {
            ids = null;

            if (string.IsNullOrWhiteSpace(queues))
            {
                return true;
            }

            var parsed = new List<int>();

            foreach (var entry in queues.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!int.TryParse(entry, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
                {
                    return false;
                }

                parsed.Add(id);
            }

            ids = parsed.Count == 0 ? null : parsed;
            return true;
        }
    }
}
