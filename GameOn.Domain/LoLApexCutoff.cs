// <copyright file="LoLApexCutoff.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System;

    /// <summary>
    /// How many players an apex tier (Grandmaster, Challenger) holds on the platform, and the fewest LP among
    /// them, read once a day from league-v4. Kept day by day.
    /// </summary>
    public class LoLApexCutoff
    {
        /// <summary>
        /// Gets or sets the primary key ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the day of the reading (UTC date, midnight).
        /// </summary>
        public DateTime Day { get; set; }

        /// <summary>
        /// Gets or sets the queue (RANKED_SOLO_5x5 or RANKED_FLEX_SR).
        /// </summary>
        public string QueueType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the tier (GRANDMASTER or CHALLENGER).
        /// </summary>
        public string Tier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many players the tier holds.
        /// </summary>
        public int Places { get; set; }

        /// <summary>
        /// Gets or sets the fewest LP among them: what it took to be in the tier that day.
        /// </summary>
        public int MinLp { get; set; }

        /// <summary>
        /// Gets or sets when it was read (UTC).
        /// </summary>
        public DateTime ReadOn { get; set; } = DateTime.UtcNow;
    }
}
