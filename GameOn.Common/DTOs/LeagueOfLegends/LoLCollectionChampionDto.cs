// <copyright file="LoLCollectionChampionDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLCollectionChampionDto class. The skins an account owns on one champion.
    /// </summary>
    public class LoLCollectionChampionDto
    {
        /// <summary>
        /// Gets or sets the champion ID.
        /// </summary>
        public int ChampionId { get; set; }

        /// <summary>
        /// Gets or sets the skin IDs owned (champion ID × 1000 + skin number), base skin excluded.
        /// </summary>
        public List<int> SkinIds { get; set; } = new List<int>();
    }
}
