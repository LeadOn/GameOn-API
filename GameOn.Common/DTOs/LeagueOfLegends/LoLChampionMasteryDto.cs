// <copyright file="LoLChampionMasteryDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends
{
    /// <summary>
    /// LoLChampionMasteryDto class. An account's mastery of one champion.
    /// </summary>
    public class LoLChampionMasteryDto
    {
        /// <summary>
        /// Gets or sets the champion ID (Data Dragon's key).
        /// </summary>
        public int ChampionId { get; set; }

        /// <summary>
        /// Gets or sets the mastery level.
        /// </summary>
        public int Level { get; set; }

        /// <summary>
        /// Gets or sets the mastery points.
        /// </summary>
        public int Points { get; set; }

        /// <summary>
        /// Gets or sets when the champion was last played (UTC).
        /// </summary>
        public DateTime? LastPlayedOn { get; set; }

        /// <summary>
        /// Gets or sets the season milestone reached on the champion.
        /// </summary>
        public int SeasonMilestone { get; set; }

        /// <summary>
        /// Gets or sets the marks of mastery the next level requires.
        /// </summary>
        public int MarksRequired { get; set; }

        /// <summary>
        /// Gets or sets the marks of mastery earned towards the next level.
        /// </summary>
        public int MarksEarned { get; set; }
    }
}
