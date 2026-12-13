// <copyright file="LoLCollectionDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLCollectionDto class. The champions and skins an account owns, as the desktop app last read them.
    /// </summary>
    public class LoLCollectionDto
    {
        /// <summary>
        /// Gets or sets when the desktop app read them (UTC).
        /// </summary>
        public DateTime? ReadOn { get; set; }

        /// <summary>
        /// Gets or sets the champions owned, null when the app that sent the skins did not read them.
        /// </summary>
        public List<int>? OwnedChampionIds { get; set; }

        /// <summary>
        /// Gets or sets how many skins are owned, base skins excluded.
        /// </summary>
        public int SkinCount { get; set; }

        /// <summary>
        /// Gets or sets the skins owned, by champion.
        /// </summary>
        public List<LoLCollectionChampionDto> Skins { get; set; } = new List<LoLCollectionChampionDto>();
    }
}
