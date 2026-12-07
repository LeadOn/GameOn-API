// <copyright file="PokelolAccount.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The Riot account a run follows.
    /// </summary>
    public class PokelolAccount
    {
        /// <summary>
        /// Gets or sets the PUUID.
        /// </summary>
        public string? Puuid { get; set; }

        /// <summary>
        /// Gets or sets the Riot ID (Name#TAG).
        /// </summary>
        public string? RiotId { get; set; }
    }
}
