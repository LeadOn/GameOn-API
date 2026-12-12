// <copyright file="NuzlolGameLinkDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    /// <summary>
    /// A crew game as one NuzLoL run recorded it: which run, and the game's record in it.
    /// </summary>
    public class NuzlolGameLinkDto
    {
        /// <summary>
        /// Gets or sets the match ID.
        /// </summary>
        public string MatchId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the LoL account that played the game: the run's own, a smurf included.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the account's team in the game (100 or 200), null when the game is not stored.
        /// </summary>
        public int? TeamId { get; set; }

        /// <summary>
        /// Gets or sets the run's ID.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets the run's number for its owner.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the run's queue mode.
        /// </summary>
        public string Mode { get; set; } = "solo";

        /// <summary>
        /// Gets or sets the run's status today.
        /// </summary>
        public string Status { get; set; } = "active";

        /// <summary>
        /// Gets or sets the run's owner.
        /// </summary>
        public NuzlolPlayerRefDto Player { get; set; } = new NuzlolPlayerRefDto();

        /// <summary>
        /// Gets or sets the nickname of the run's champion that played the game, empty when it has none.
        /// </summary>
        public string Nickname { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the game as the run recorded it.
        /// </summary>
        public NuzlolGameRecord Game { get; set; } = new NuzlolGameRecord();
    }
}
