// <copyright file="NuzlolMeDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What NuzLoL knows about the signed-in player.
    /// </summary>
    public class NuzlolMeDto
    {
        /// <summary>
        /// Gets or sets the player ID.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the Riot ID followed.
        /// </summary>
        public string? RiotId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the player has linked a Riot account.
        /// </summary>
        public bool HasRiotAccount { get; set; }

        /// <summary>
        /// Gets or sets the run being played, the latest when there is one per queue.
        /// </summary>
        public int? ActiveRunId { get; set; }

        /// <summary>
        /// Gets or sets the runs being played: at most one per queue (starter, active or paused).
        /// </summary>
        public List<int> ActiveRunIds { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets every run of the player, latest first.
        /// </summary>
        public List<NuzlolRunCardDto> Runs { get; set; } = new List<NuzlolRunCardDto>();

        /// <summary>
        /// Gets or sets the rules offered for the next run.
        /// </summary>
        public NuzlolRules DefaultRules { get; set; } = new NuzlolRules();

        /// <summary>
        /// Gets or sets how many skins the player owns on their main account, once the League client was read. The
        /// answer to <c>POST me/skins</c> gives those of the account just read instead (a smurf, maybe).
        /// </summary>
        public int? OwnedSkins { get; set; }

        /// <summary>
        /// Gets or sets when the owned skins were last read (same account as <see cref="OwnedSkins"/>).
        /// </summary>
        public DateTime? OwnedSkinsUpdatedOn { get; set; }
    }
}
