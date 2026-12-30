// <copyright file="PokelolTradeChampionDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    /// <summary>
    /// A champion as a trade shows it: what a shared game shows of it, and what picks it.
    /// </summary>
    public class PokelolTradeChampionDto : PokelolMateChampionDto
    {
        /// <summary>
        /// Gets or sets the champion's UID in its run.
        /// </summary>
        public string Uid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the archetype.
        /// </summary>
        public string? Build { get; set; }

        /// <summary>
        /// Gets or sets where it stands in its run: team or pc, traded once a trade gave it away.
        /// </summary>
        public string Place { get; set; } = "team";

        /// <summary>
        /// Gets or sets its health points, which follow it; null before rules version 6.
        /// </summary>
        public int? Hp { get; set; }

        /// <summary>
        /// Gets or sets the poison, burn or freeze it suffers from, which follows it too; null without one.
        /// </summary>
        public PokelolAilment? Ailment { get; set; }

        /// <summary>
        /// Gets or sets how many times it evolved: each evolution raises the health points it may have.
        /// </summary>
        public int EvolutionStage { get; set; }
    }
}
