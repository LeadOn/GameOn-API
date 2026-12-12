// <copyright file="PokelolAdminRunDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;

    /// <summary>
    /// A run in the admin list, any status.
    /// </summary>
    public class PokelolAdminRunDto
    {
        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the player playing the run.
        /// </summary>
        public PokelolPlayerRefDto Player { get; set; } = new PokelolPlayerRefDto();

        /// <summary>
        /// Gets or sets the run number, counted per player.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the mode: solo, flex or normal.
        /// </summary>
        public string Mode { get; set; } = "solo";

        /// <summary>
        /// Gets or sets the status: starter, active, paused, parked, over or abandoned.
        /// </summary>
        public string Status { get; set; } = "starter";

        /// <summary>
        /// Gets or sets how many games the run survived.
        /// </summary>
        public int Survived { get; set; }

        /// <summary>
        /// Gets or sets when the run was created (UTC).
        /// </summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>
        /// Gets or sets when the run was last written (UTC). A synchronisation writes an active run every few minutes,
        /// even without a new game: an edit is matched on <see cref="PokelolAdminRunDocumentDto.Revision"/> instead.
        /// </summary>
        public DateTime UpdatedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the run holds an undo point (the last game can be undone).
        /// </summary>
        public bool HasUndo { get; set; }
    }
}
