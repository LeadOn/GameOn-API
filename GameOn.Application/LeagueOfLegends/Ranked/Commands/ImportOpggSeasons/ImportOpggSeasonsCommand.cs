// <copyright file="ImportOpggSeasonsCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Commands.ImportOpggSeasons
{
    using GameOn.Common.DTOs.LeagueOfLegends;
    using MediatR;

    /// <summary>
    /// ImportOpggSeasonsCommand class. Imports missing historical season ranks, peaks, W/L records and main champion
    /// from OP.GG, and optionally fills missing <c>SeasonId</c> values on stored rank history snapshots.
    /// </summary>
    public class ImportOpggSeasonsCommand : IRequest<ImportLoLOpggSeasonsResultDto>
    {
        /// <summary>
        /// Gets or sets an optional player ID. When null, every non-archived crew account with a Riot ID is scanned.
        /// </summary>
        public int? PlayerId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to also include accounts outside the crew when <see cref="PlayerId"/> is null.
        /// </summary>
        public bool IncludeOutOfCrew { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether OP.GG may also write End ranks on splits where JungleDiff already
        /// has rank history snapshots (still never overwrites admin or client values).
        /// </summary>
        public bool OverwriteSnapshots { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to also backfill missing <c>SeasonId</c> values on
        /// <c>LeagueOfLegendsRankHistory</c> rows for the targeted accounts. Defaults to true.
        /// </summary>
        public bool BackfillRankHistorySeasons { get; set; } = true;
    }
}
