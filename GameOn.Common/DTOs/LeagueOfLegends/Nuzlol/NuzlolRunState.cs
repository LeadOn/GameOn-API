// <copyright file="NuzlolRunState.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Nuzlol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The whole document of a NuzLoL run, as the rule engine reads and writes it.
    /// </summary>
    public class NuzlolRunState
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
        public NuzlolAccount? Account { get; set; }

        /// <summary>
        /// Gets or sets the rules.
        /// </summary>
        public NuzlolRules Rules { get; set; } = new NuzlolRules();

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
        public List<NuzlolStarterOption> StarterOptions { get; set; } = new List<NuzlolStarterOption>();

        /// <summary>
        /// Gets or sets every champion the run ever had, fallen ones included.
        /// </summary>
        public List<NuzlolChampion> Champions { get; set; } = new List<NuzlolChampion>();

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
        public List<NuzlolGameRecord> Games { get; set; } = new List<NuzlolGameRecord>();

        /// <summary>
        /// Gets or sets the journal.
        /// </summary>
        public List<NuzlolJournalEntry> Journal { get; set; } = new List<NuzlolJournalEntry>();

        /// <summary>
        /// Gets or sets the capture wheels.
        /// </summary>
        public List<NuzlolWheel> Wheels { get; set; } = new List<NuzlolWheel>();

        /// <summary>
        /// Gets or sets the eggs.
        /// </summary>
        public List<NuzlolEgg> Eggs { get; set; } = new List<NuzlolEgg>();

        /// <summary>
        /// Gets or sets every champion faced in a game that counted (numeric keys): wheels and eggs only offer champions never faced.
        /// </summary>
        public List<string> Faced { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the tier badges earned, by tier.
        /// </summary>
        public Dictionary<string, NuzlolBadge> Badges { get; set; } = new Dictionary<string, NuzlolBadge>();

        /// <summary>
        /// Gets or sets the pauses.
        /// </summary>
        public List<NuzlolPause> Pauses { get; set; } = new List<NuzlolPause>();

        /// <summary>
        /// Gets or sets the capture rounds.
        /// </summary>
        public NuzlolRounds Rounds { get; set; } = new NuzlolRounds();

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
        public NuzlolRank? Rank { get; set; }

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
        public NuzlolGameEvent? NextEvent { get; set; }

        /// <summary>
        /// Gets or sets the enemies' skins of the game in progress, read by the local bridge.
        /// </summary>
        public NuzlolLiveSkins? LiveSkins { get; set; }

        /// <summary>
        /// Gets or sets the items checked during the game in progress (desktop app).
        /// </summary>
        public NuzlolLiveCheck? LiveCheck { get; set; }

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
        public List<NuzlolLootBox> Loot { get; set; } = new List<NuzlolLootBox>();

        /// <summary>
        /// Gets or sets a value indicating whether a Poké Ball is thrown at the first champion not in the run killed next.
        /// </summary>
        public bool BallArmed { get; set; }

        /// <summary>
        /// Gets or sets the theft under way, null without one: one at a time.
        /// </summary>
        public NuzlolRocket? Rocket { get; set; }

        /// <summary>
        /// Gets or sets the valid game count at Team Rocket's last attack; null before any.
        /// </summary>
        public int? LastRocketGame { get; set; }
    }
}
