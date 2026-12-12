// <copyright file="NuzlolAdminRunEditRequest.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    /// <summary>
    /// An admin's edit of a run: the whole document, replaced at once.
    /// </summary>
    public class NuzlolAdminRunEditRequest
    {
        /// <summary>
        /// Gets or sets the document to store. Its ID, player, number, creation date and mode are kept from the stored run.
        /// </summary>
        public NuzlolRunState State { get; set; } = new NuzlolRunState();

        /// <summary>
        /// Gets or sets the <see cref="NuzlolAdminRunDocumentDto.Revision"/> the document was read at: the edit is refused
        /// when the stored document changed since.
        /// </summary>
        public string Revision { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets why the run is edited, written in its journal (optional, 200 characters at most).
        /// </summary>
        public string? Reason { get; set; }
    }
}
