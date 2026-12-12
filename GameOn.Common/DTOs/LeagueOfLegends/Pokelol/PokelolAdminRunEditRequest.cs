// <copyright file="PokelolAdminRunEditRequest.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// An admin's edit of a run: the whole document, replaced at once.
    /// </summary>
    public class PokelolAdminRunEditRequest
    {
        /// <summary>
        /// Gets or sets the document to store. Its ID, player, number, creation date and mode are kept from the stored run.
        /// </summary>
        public PokelolRunState State { get; set; } = new PokelolRunState();

        /// <summary>
        /// Gets or sets the <see cref="PokelolAdminRunDocumentDto.Revision"/> the document was read at: the edit is refused
        /// when the stored document changed since.
        /// </summary>
        public string Revision { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets why the run is edited, written in its journal (optional, 200 characters at most).
        /// </summary>
        public string? Reason { get; set; }
    }
}
