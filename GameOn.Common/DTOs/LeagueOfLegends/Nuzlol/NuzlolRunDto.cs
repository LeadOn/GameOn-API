// <copyright file="NuzlolRunDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A run as the front reads it: the document plus what the rules derive from it.
    /// </summary>
    public class NuzlolRunDto
    {
        /// <summary>
        /// Gets or sets the run document.
        /// </summary>
        public NuzlolRunState Run { get; set; } = new NuzlolRunState();

        /// <summary>
        /// Gets or sets the player.
        /// </summary>
        public NuzlolPlayerRefDto Player { get; set; } = new NuzlolPlayerRefDto();

        /// <summary>
        /// Gets or sets a value indicating whether the viewer owns the run and may act on it.
        /// </summary>
        public bool CanEdit { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the run was created under an older version of the rules.
        /// </summary>
        public bool Outdated { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the last game can be undone.
        /// </summary>
        public bool CanUndo { get; set; }

        /// <summary>
        /// Gets or sets the team size, extra slots included.
        /// </summary>
        public int TeamSize { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the team can be edited now.
        /// </summary>
        public bool CanEditTeam { get; set; }

        /// <summary>
        /// Gets or sets the report.
        /// </summary>
        public NuzlolRunSummaryDto Summary { get; set; } = new NuzlolRunSummaryDto();

        /// <summary>
        /// Gets or sets the rest and risk status of each living champion, by UID.
        /// </summary>
        public Dictionary<string, NuzlolChampionStatusDto> ChampionStatus { get; set; } = new Dictionary<string, NuzlolChampionStatusDto>();

        /// <summary>
        /// Gets or sets what the last synchronisation said, when it has something to say (waiting for LP...).
        /// </summary>
        public string? SyncMessage { get; set; }

        /// <summary>
        /// Gets or sets when the run last looked for new games.
        /// </summary>
        public DateTime? LastSyncOn { get; set; }

        /// <summary>
        /// Gets or sets the skins the run's player owns, by numeric champion key; empty until the local bridge has read them.
        /// </summary>
        public Dictionary<string, List<NuzlolSkinDto>> OwnedSkins { get; set; } = new Dictionary<string, List<NuzlolSkinDto>>();

        /// <summary>
        /// Gets or sets the keys of the champions the run's account owns in League ("103"); null when unknown (never read
        /// by the desktop app, or the run seen without its context).
        /// </summary>
        public List<string>? OwnedChampions { get; set; }

        /// <summary>
        /// Gets or sets what the next games that count are worth, the next one first: computed on each read, never
        /// stored, empty for a run that is not in progress. A capture game, a rare double XP or gold objective, or null
        /// for a game without an event. A round opened meanwhile (by LP, or by a win in the last
        /// placement game) turns the game it falls on into a capture game.
        /// </summary>
        public List<NuzlolGameEvent?> Upcoming { get; set; } = new List<NuzlolGameEvent?>();

        /// <summary>
        /// Gets or sets the other crew runs that played the same games, by match ID; empty when the run played alone.
        /// </summary>
        public Dictionary<string, List<NuzlolMateDto>> Mates { get; set; } = new Dictionary<string, List<NuzlolMateDto>>();

        /// <summary>
        /// Gets or sets the valid games the run waits before it may trade with another player again (0: it may).
        /// </summary>
        public int TradeWait { get; set; }

        /// <summary>
        /// Gets or sets what each level unlocks under this run's version of the rules.
        /// </summary>
        public Dictionary<int, string> LevelPerks { get; set; } = new Dictionary<int, string>();

        /// <summary>
        /// Gets or sets in how many games that count the next access to the PC comes, at the earliest and at the latest
        /// (equal before rules version 5): when exactly is not told.
        /// </summary>
        public NuzlolPcAccessDto PcAccess { get; set; } = new NuzlolPcAccessDto();

        /// <summary>
        /// Gets or sets its trade offers, for its owner only (empty for anyone else): the pending ones, made or received,
        /// then those answered in the last three days.
        /// </summary>
        public List<NuzlolTradeDto> Trades { get; set; } = new List<NuzlolTradeDto>();
    }
}
