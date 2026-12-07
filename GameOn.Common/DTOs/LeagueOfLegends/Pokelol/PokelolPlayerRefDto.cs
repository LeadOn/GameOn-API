// <copyright file="PokelolPlayerRefDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The GameOn! player behind a run.
    /// </summary>
    public class PokelolPlayerRefDto
    {
        /// <summary>
        /// Gets or sets the player ID.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the nickname.
        /// </summary>
        public string Nickname { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Riot ID (Name#TAG).
        /// </summary>
        public string? RiotId { get; set; }

        /// <summary>
        /// Gets or sets the profile picture.
        /// </summary>
        public string? ProfilePictureUrl { get; set; }

        /// <summary>
        /// Gets or sets the League profile icon.
        /// </summary>
        public int? LolIconId { get; set; }
    }
}
