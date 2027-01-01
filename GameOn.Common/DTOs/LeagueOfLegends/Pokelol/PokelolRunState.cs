// <copyright file="PokelolRunState.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The whole document of a PokeLoL run, as the rule engine reads and writes it.
    /// </summary>
    public class PokelolRunState
    {
        /// <summary>
        /// Gets or sets the run ID (database key, not stored in the document).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the GameOn! player playing the run.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the run number, per player.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the mode: solo, flex or normal.
        /// </summary>
        public string Mode { get; set; } = "solo";

        /// <summary>
        /// Gets or sets the status: starter, active, paused, parked (set aside for another run of its queue), over
        /// or abandoned.
        /// </summary>
        public string Status { get; set; } = "starter";

        /// <summary>
        /// Gets or sets when the run was created.
        /// </summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>
        /// Gets or sets when the starter was picked: only games ending after it count.
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets when the run ended.
        /// </summary>
        public DateTime? EndedOn { get; set; }

        /// <summary>
        /// Gets or sets the Riot account the run follows.
        /// </summary>
        public PokelolAccount? Account { get; set; }

        /// <summary>
        /// Gets or sets the rules.
        /// </summary>
        public PokelolRules Rules { get; set; } = new PokelolRules();

        /// <summary>
        /// Gets or sets the counter behind champion, wheel and egg IDs.
        /// </summary>
        public int Seq { get; set; }

        /// <summary>
        /// Gets or sets the counter behind journal entry IDs.
        /// </summary>
        public int EventSeq { get; set; }

        /// <summary>
        /// Gets or sets the starters offered, until one is picked.
        /// </summary>
        public List<PokelolStarterOption> StarterOptions { get; set; } = new List<PokelolStarterOption>();

        /// <summary>
        /// Gets or sets every champion the run ever had, fallen ones included.
        /// </summary>
        public List<PokelolChampion> Champions { get; set; } = new List<PokelolChampion>();

        /// <summary>
        /// Gets or sets the team, by champion UID.
        /// </summary>
        public List<string> Team { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the PC (champions kept out of the team), by champion UID.
        /// </summary>
        public List<string> Pc { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the games recorded.
        /// </summary>
        public List<PokelolGameRecord> Games { get; set; } = new List<PokelolGameRecord>();

        /// <summary>
        /// Gets or sets the journal.
        /// </summary>
        public List<PokelolJournalEntry> Journal { get; set; } = new List<PokelolJournalEntry>();

        /// <summary>
        /// Gets or sets the capture wheels.
        /// </summary>
        public List<PokelolWheel> Wheels { get; set; } = new List<PokelolWheel>();

        /// <summary>
        /// Gets or sets the eggs.
        /// </summary>
        public List<PokelolEgg> Eggs { get; set; } = new List<PokelolEgg>();

        /// <summary>
        /// Gets or sets every champion faced in a game that counted (numeric keys): wheels and eggs only offer champions never faced.
        /// </summary>
        public List<string> Faced { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the tier badges earned, by tier.
        /// </summary>
        public Dictionary<string, PokelolBadge> Badges { get; set; } = new Dictionary<string, PokelolBadge>();

        /// <summary>
        /// Gets or sets the pauses.
        /// </summary>
        public List<PokelolPause> Pauses { get; set; } = new List<PokelolPause>();

        /// <summary>
        /// Gets or sets the capture rounds.
        /// </summary>
        public PokelolRounds Rounds { get; set; } = new PokelolRounds();

        /// <summary>
        /// Gets or sets how many games counted.
        /// </summary>
        public int ValidGames { get; set; }

        /// <summary>
        /// Gets or sets how many counted games were won.
        /// </summary>
        public int WinsTotal { get; set; }

        /// <summary>
        /// Gets or sets the team changes available.
        /// </summary>
        public int TeamChanges { get; set; }

        /// <summary>
        /// Gets or sets when the last team change was given: from rules version 6 the next game launched after it loses them.
        /// </summary>
        public DateTime TeamChangesOn { get; set; }

        /// <summary>
        /// Gets or sets the current win streak.
        /// </summary>
        public int Streak { get; set; }

        /// <summary>
        /// Gets or sets the best win streak.
        /// </summary>
        public int BestStreak { get; set; }

        /// <summary>
        /// Gets or sets the current rank (virtual in normal games).
        /// </summary>
        public PokelolRank? Rank { get; set; }

        /// <summary>
        /// Gets or sets the highest absolute LP reached.
        /// </summary>
        public int? PeakAbs { get; set; }

        /// <summary>
        /// Gets or sets the absolute LP the run started at.
        /// </summary>
        public int? StartAbs { get; set; }

        /// <summary>
        /// Gets or sets the simulated MMR (normal games).
        /// </summary>
        public int? Mmr { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the simulated MMR was seeded from a real rank.
        /// </summary>
        public bool MmrSeeded { get; set; }

        /// <summary>
        /// Gets or sets the simulated MMR's streak (positive for wins, negative for losses).
        /// </summary>
        public int MmrStreak { get; set; }

        /// <summary>
        /// Gets or sets the gold.
        /// </summary>
        public int Gold { get; set; }

        /// <summary>
        /// Gets or sets the shop items owned, by shop item ID.
        /// </summary>
        public Dictionary<string, int> Inventory { get; set; } = new Dictionary<string, int>();

        /// <summary>
        /// Gets or sets how many extra team slots were bought.
        /// </summary>
        public int SlotsBought { get; set; }

        /// <summary>
        /// Gets or sets the games already applied (Riot game IDs).
        /// </summary>
        public List<string> Processed { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the games skipped on purpose (remakes, other queues, undone games).
        /// </summary>
        public List<string> Ignored { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets what the next game that counts is worth, drawn after the previous one.
        /// </summary>
        public PokelolGameEvent? NextEvent { get; set; }

        /// <summary>
        /// Gets or sets the enemies' skins of the game in progress, read by the local bridge.
        /// </summary>
        public PokelolLiveSkins? LiveSkins { get; set; }

        /// <summary>
        /// Gets or sets the items checked during the game in progress (desktop app).
        /// </summary>
        public PokelolLiveCheck? LiveCheck { get; set; }

        /// <summary>
        /// Gets or sets the version of the rules engine the run was created under. A run older than the last major
        /// version is shown as such: some of the newer rules (the defeat when the team falls, the end at Challenger)
        /// do not apply to it. A minor version since does not flag it.
        /// </summary>
        public int Version { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the run was won (Challenger reached).
        /// </summary>
        public bool Won { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the LP are simulated: a ranked run started at Challenger keeps
        /// the tier and counts virtual points, as a normal run does.
        /// </summary>
        public bool SimulatedLp { get; set; }

        /// <summary>
        /// Gets or sets when the run was last made the active one of its queue: the games played while it was set
        /// aside are not its own.
        /// </summary>
        public DateTime? ActiveSince { get; set; }

        /// <summary>
        /// Gets or sets the one-time upgrades already applied to the run, by name.
        /// </summary>
        public List<string> Upgrades { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the valid games the run counted at its last trade with another player, null before any.
        /// </summary>
        public int? LastTradeGame { get; set; }

        /// <summary>
        /// Gets or sets the valid game count at the last access to the PC granted by the games (from rules version 5).
        /// </summary>
        public int LastPcAccess { get; set; }

        /// <summary>
        /// Gets or sets the chests earned by meeting objectives, those opened included.
        /// </summary>
        public List<PokelolLootBox> Loot { get; set; } = new List<PokelolLootBox>();

        /// <summary>
        /// Gets or sets a value indicating whether a Poké Ball is thrown at the first champion not in the run killed next.
        /// </summary>
        public bool BallArmed { get; set; }

        /// <summary>
        /// Gets or sets the theft under way, null without one: one at a time.
        /// </summary>
        public PokelolRocket? Rocket { get; set; }

        /// <summary>
        /// Gets or sets the valid game count at Team Rocket's last attack; null before any.
        /// </summary>
        public int? LastRocketGame { get; set; }

        /// <summary>
        /// Gets or sets the valid game count at the last Pokémon Center (from rules version 6).
        /// </summary>
        public int LastCenter { get; set; }

        /// <summary>
        /// Gets or sets the daycare reached, open or keeping champions; null without one (from rules version 6).
        /// </summary>
        public PokelolDaycare? Daycare { get; set; }

        /// <summary>
        /// Gets or sets the valid game count at the last daycare (from rules version 6).
        /// </summary>
        public int LastDaycare { get; set; }

        /// <summary>
        /// Gets or sets the weather over the next games (from rules version 6); null under a clear sky.
        /// </summary>
        public PokelolWeather? Weather { get; set; }

        /// <summary>
        /// Gets or sets the crossroads to choose at before the next game (from rules version 6), null without one.
        /// </summary>
        public PokelolCrossroads? Crossroads { get; set; }

        /// <summary>
        /// Gets or sets the path taken at the last crossroads, null once it ended.
        /// </summary>
        public PokelolPath? Path { get; set; }

        /// <summary>
        /// Gets or sets how many games that count the run had when the last path ended, or its crossroads was passed without a choice.
        /// </summary>
        public int LastCrossroads { get; set; }

        /// <summary>
        /// Gets or sets the travelling merchant, while he is there.
        /// </summary>
        public PokelolMerchant? Merchant { get; set; }

        /// <summary>
        /// Gets or sets how many games that count the run had when he was last met.
        /// </summary>
        public int LastMerchant { get; set; }

        /// <summary>
        /// Gets or sets the last game each nemesis was avenged on in, by champion key: its kills count from there.
        /// </summary>
        public Dictionary<string, int> Avenged { get; set; } = new Dictionary<string, int>();
    }
}
