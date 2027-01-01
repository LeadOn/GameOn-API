// <copyright file="PokelolRunDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A run as the front reads it: the document plus what the rules derive from it.
    /// </summary>
    public class PokelolRunDto
    {
        /// <summary>
        /// Gets or sets the run document.
        /// </summary>
        public PokelolRunState Run { get; set; } = new PokelolRunState();

        /// <summary>
        /// Gets or sets the player.
        /// </summary>
        public PokelolPlayerRefDto Player { get; set; } = new PokelolPlayerRefDto();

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
        public PokelolRunSummaryDto Summary { get; set; } = new PokelolRunSummaryDto();

        /// <summary>
        /// Gets or sets the rest and risk status of each living champion, by UID.
        /// </summary>
        public Dictionary<string, PokelolChampionStatusDto> ChampionStatus { get; set; } = new Dictionary<string, PokelolChampionStatusDto>();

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
        public Dictionary<string, List<PokelolSkinDto>> OwnedSkins { get; set; } = new Dictionary<string, List<PokelolSkinDto>>();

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
        public List<PokelolGameEvent?> Upcoming { get; set; } = new List<PokelolGameEvent?>();

        /// <summary>
        /// Gets or sets the other crew runs that played the same games, by match ID; empty when the run played alone.
        /// </summary>
        public Dictionary<string, List<PokelolMateDto>> Mates { get; set; } = new Dictionary<string, List<PokelolMateDto>>();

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
        public PokelolPcAccessDto PcAccess { get; set; } = new PokelolPcAccessDto();

        /// <summary>
        /// Gets or sets its trade offers, for its owner only (empty for anyone else): the pending ones, made or received,
        /// then those answered in the last three days.
        /// </summary>
        public List<PokelolTradeDto> Trades { get; set; } = new List<PokelolTradeDto>();

        /// <summary>
        /// Gets or sets in how many games that count the team reaches the next Pokémon Center; null before rules version 6.
        /// </summary>
        public int? CenterIn { get; set; }

        /// <summary>
        /// Gets or sets in how many games that count the team reaches the next daycare; null before rules version 6.
        /// </summary>
        public int? DaycareIn { get; set; }

        /// <summary>
        /// Gets or sets the weather over the next games; null under a clear sky, and always before rules version 6.
        /// </summary>
        public PokelolWeatherDto? Weather { get; set; }

        /// <summary>
        /// Gets or sets in how many games the team reaches the next crossroads; null while one is open or a path is followed, and before rules version 6.
        /// </summary>
        public int? CrossroadsIn { get; set; }

        /// <summary>
        /// Gets or sets in how many games the team meets the travelling merchant; null while he is there and before rules version 6.
        /// </summary>
        public int? MerchantIn { get; set; }

        /// <summary>
        /// Gets or sets the nemesis, null without one.
        /// </summary>
        public PokelolNemesis? Nemesis { get; set; }
    }
}
