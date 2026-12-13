// <copyright file="PokelolTrade.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A PokeLoL trade offer between two players' runs of one queue: each gives a champion, and may add gold. Pending
    /// until the player asked accepts or refuses it, or the one offering cancels it; what it changes is written into
    /// both runs' documents.
    /// </summary>
    public class PokelolTrade
    {
        /// <summary>
        /// Gets or sets the offer ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the run offering.
        /// </summary>
        public int FromRunId { get; set; }

        /// <summary>
        /// Gets or sets the run asked. No foreign key: SQL Server refuses two cascading paths to one table, and an offer
        /// whose run is gone is merely void.
        /// </summary>
        public int ToRunId { get; set; }

        /// <summary>
        /// Gets or sets the UID of the champion the run offering gives.
        /// </summary>
        public string FromUid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the UID of the champion asked of the other run.
        /// </summary>
        public string ToUid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gold the run offering adds.
        /// </summary>
        public int FromGold { get; set; }

        /// <summary>
        /// Gets or sets the gold asked of the other run.
        /// </summary>
        public int ToGold { get; set; }

        /// <summary>
        /// Gets or sets the status: pending, accepted, refused or cancelled.
        /// </summary>
        public string Status { get; set; } = "pending";

        /// <summary>
        /// Gets or sets when the offer was made (UTC).
        /// </summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>
        /// Gets or sets when it was answered (UTC).
        /// </summary>
        public DateTime? ResolvedOn { get; set; }

        /// <summary>
        /// Gets or sets the run offering.
        /// </summary>
        [JsonIgnore]
        public virtual PokelolRun FromRun { get; set; } = null!;
    }
}
