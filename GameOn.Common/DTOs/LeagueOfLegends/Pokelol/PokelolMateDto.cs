// <copyright file="PokelolMateDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// Another crew member's run that played the same game: who, with which champion, and a glimpse of that run.
    /// </summary>
    public class PokelolMateDto
    {
        /// <summary>
        /// Gets or sets the other run's ID.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets the other run's number for its owner.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the other run's queue mode.
        /// </summary>
        public string Mode { get; set; } = "solo";

        /// <summary>
        /// Gets or sets the other run's status.
        /// </summary>
        public string Status { get; set; } = "active";

        /// <summary>
        /// Gets or sets the other run's owner.
        /// </summary>
        public PokelolPlayerRefDto Player { get; set; } = new PokelolPlayerRefDto();

        /// <summary>
        /// Gets or sets a value indicating whether the mate was on the same team.
        /// </summary>
        public bool Ally { get; set; }

        /// <summary>
        /// Gets or sets the Data Dragon ID of the champion the mate played.
        /// </summary>
        public string? ChampionId { get; set; }

        /// <summary>
        /// Gets or sets the name of the champion the mate played.
        /// </summary>
        public string ChampionName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the game counted in the mate's run.
        /// </summary>
        public bool Valid { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the mate won.
        /// </summary>
        public bool Win { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the mate's champion died in that game.
        /// </summary>
        public bool Died { get; set; }

        /// <summary>
        /// Gets or sets the game's number in the mate's run.
        /// </summary>
        public int No { get; set; }

        /// <summary>
        /// Gets or sets the mate's run rank today.
        /// </summary>
        public PokelolRank? Rank { get; set; }

        /// <summary>
        /// Gets or sets the mate's team today.
        /// </summary>
        public List<PokelolMateChampionDto> Team { get; set; } = new List<PokelolMateChampionDto>();
    }
}
