// <copyright file="NuzlolAdminRunDocumentDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    /// <summary>
    /// A run as an admin edits it: its columns and its whole document, as the rule engine stores it.
    /// </summary>
    public class NuzlolAdminRunDocumentDto : NuzlolAdminRunDto
    {
        /// <summary>
        /// Gets or sets the fingerprint of the stored document: an edit sends it back, and is refused when the document
        /// changed since (a game, an action).
        /// </summary>
        public string Revision { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the run document.
        /// </summary>
        public NuzlolRunState State { get; set; } = new NuzlolRunState();
    }
}
