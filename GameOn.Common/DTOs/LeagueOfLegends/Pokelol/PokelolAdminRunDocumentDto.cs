// <copyright file="PokelolAdminRunDocumentDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// A run as an admin edits it: its columns and its whole document, as the rule engine stores it.
    /// </summary>
    public class PokelolAdminRunDocumentDto : PokelolAdminRunDto
    {
        /// <summary>
        /// Gets or sets the fingerprint of the stored document: an edit sends it back, and is refused when the document
        /// changed since (a game, an action).
        /// </summary>
        public string Revision { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the run document.
        /// </summary>
        public PokelolRunState State { get; set; } = new PokelolRunState();
    }
}
