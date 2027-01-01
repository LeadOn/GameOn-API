// <copyright file="PokelolChampion.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// A champion owned by a run.
    /// </summary>
    public class PokelolChampion
    {
        /// <summary>
        /// Gets or sets the champion's ID within the run (c1, c2...).
        /// </summary>
        public string Uid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Data Dragon ID, for images.
        /// </summary>
        public string ChampionId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the numeric champion key.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the champion title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the skin the champion wears for the whole run.
        /// </summary>
        public int SkinNum { get; set; }

        /// <summary>
        /// Gets or sets the skin name.
        /// </summary>
        public string SkinName { get; set; } = "Skin de base";

        /// <summary>
        /// Gets or sets a value indicating whether the skin is still to draw (owned skins not read yet).
        /// </summary>
        public bool SkinPending { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the champion is shiny: a better chance of kill drops and the skin its
        /// owner likes; before rules version 6, every build allowed and affinity never moves it.
        /// </summary>
        public bool Shiny { get; set; }

        /// <summary>
        /// Gets or sets the imposed archetype (Support, AP, Critique, Létalité, On-hit, Bruiser, Tank).
        /// </summary>
        public string? Build { get; set; }

        /// <summary>
        /// Gets or sets the imposed build.
        /// </summary>
        public PokelolKit Kit { get; set; } = new PokelolKit();

        /// <summary>
        /// Gets or sets the second build unlocked at level 8.
        /// </summary>
        public PokelolKit? Kit2 { get; set; }

        /// <summary>
        /// Gets or sets the extra items allowed, one slot per level from 2 (0 for an empty slot).
        /// </summary>
        public List<int> ExtraItems { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the second keystone allowed from level 3.
        /// </summary>
        public int? ExtraKeystone { get; set; }

        /// <summary>
        /// Gets or sets the second rune page allowed from level 3 (rules version 2 and later), whose keystone is
        /// <see cref="ExtraKeystone"/>. Null on a version-1 run, which allows the keystone alone, and on a second
        /// keystone chosen before 2026-12-14.
        /// </summary>
        public PokelolRunePage? ExtraPage { get; set; }

        /// <summary>
        /// Gets or sets the one-time perks already spent.
        /// </summary>
        public PokelolPerksUsed PerksUsed { get; set; } = new PokelolPerksUsed();

        /// <summary>
        /// Gets or sets the build the next game records: build (level 5) or second (level 8).
        /// </summary>
        public string? PendingRecord { get; set; }

        /// <summary>
        /// Gets or sets the nickname given by the player.
        /// </summary>
        public string Nickname { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the level (one win, one level).
        /// </summary>
        public int Level { get; set; } = 1;

        /// <summary>
        /// Gets or sets a value indicating whether it is halfway to the next level: a defeat is worth half a level from
        /// rules version 6 (a whole one for the best of the losers), the second one raises it.
        /// </summary>
        public bool HalfLevel { get; set; }

        /// <summary>
        /// Gets or sets the status: alive, dead (lost a game), gone (left from neglect), traded (given to another
        /// player's run, see <see cref="TradedWith"/>) or stolen (by Team Rocket, for a while: it keeps its place in the
        /// team, see <see cref="PokelolRunState.Rocket"/>).
        /// </summary>
        public string Status { get; set; } = "alive";

        /// <summary>
        /// Gets or sets the affinity (0-5).
        /// </summary>
        public int Affinity { get; set; }

        /// <summary>
        /// Gets or sets how many games in a row it spent at 0 affinity.
        /// </summary>
        public int Idle { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether half an affinity point is already lost: a champion the player does not
        /// own loses one point every other game (<see cref="PokelolRules.UnownedHalfDecay"/>), the second one takes it.
        /// </summary>
        public bool HalfDecay { get; set; }

        /// <summary>
        /// Gets or sets how many counted games it spent on the PC since it was last played. No longer counted since
        /// 2026-12-10 (a champion never leaves the PC); old runs keep their last value.
        /// </summary>
        public int PcIdle { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether it may still be given a nickname: on arrival (until its first game) or on evolving.
        /// </summary>
        public bool RenameOpen { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the champion is sad (neglected).
        /// </summary>
        public bool Sad { get; set; }

        /// <summary>
        /// Gets or sets the games the champion still sits out. At the affinity limit it rests: it cannot be played,
        /// counts down on each game that counts without it, then comes back one point under the limit.
        /// </summary>
        public int RestLeft { get; set; }

        /// <summary>
        /// Gets or sets when the champion joined the run.
        /// </summary>
        public DateTime ObtainedOn { get; set; }

        /// <summary>
        /// Gets or sets how it joined: starter, wheel, kill, egg or trade.
        /// </summary>
        public string ObtainedHow { get; set; } = "starter";

        /// <summary>
        /// Gets or sets the run game it joined on (0 for the starter).
        /// </summary>
        public int ObtainedGame { get; set; }

        /// <summary>
        /// Gets or sets when it fell.
        /// </summary>
        public DateTime? DiedOn { get; set; }

        /// <summary>
        /// Gets or sets the run game it fell on.
        /// </summary>
        public int? DeathGame { get; set; }

        /// <summary>
        /// Gets or sets why it fell: defeat or neglect.
        /// </summary>
        public string? DeathCause { get; set; }

        /// <summary>
        /// Gets or sets the champion it fell against.
        /// </summary>
        public PokelolChampionRef? DeathAgainst { get; set; }

        /// <summary>
        /// Gets or sets the KDA of its last game.
        /// </summary>
        public string? DeathKda { get; set; }

        /// <summary>
        /// Gets or sets how many times it was brought back.
        /// </summary>
        public int Revived { get; set; }

        /// <summary>
        /// Gets or sets when it was given to another player's run (status traded).
        /// </summary>
        public DateTime? TradedOn { get; set; }

        /// <summary>
        /// Gets or sets the name of the player it was given to (status traded).
        /// </summary>
        public string? TradedWith { get; set; }

        /// <summary>
        /// Gets or sets the champion's stats over the run.
        /// </summary>
        public PokelolChampionStats Stats { get; set; } = new PokelolChampionStats();

        /// <summary>
        /// Gets or sets the run games it played.
        /// </summary>
        public List<int> History { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the run's valid game count from which it may parent an egg again.
        /// </summary>
        public int EggCooldownUntil { get; set; }

        /// <summary>
        /// Gets or sets the archetype a capricious champion insisted on, from before rests replaced whims. Cleared
        /// when the run is read; kept so that older runs still deserialize.
        /// </summary>
        public string? Whim { get; set; }

        /// <summary>
        /// Gets or sets the build that went with a whim. Cleared when the run is read, like <see cref="Whim"/>.
        /// </summary>
        public PokelolKit? WhimKit { get; set; }

        /// <summary>
        /// Gets or sets the champion before its level 10 evolution, null when it has not evolved: its second life falls back to it.
        /// </summary>
        public PokelolEvolution? PreEvolution { get; set; }

        /// <summary>
        /// Gets or sets how many times it evolved, from rules version 5: 1 from level 5, 2 from level 10.
        /// </summary>
        public int EvolutionStage { get; set; }

        /// <summary>
        /// Gets or sets the skins it earned by evolving (rules version 5), in order: two at most. Its owner dresses it in
        /// one of them or in the base skin.
        /// </summary>
        public List<PokelolSkinDto> EvolvedSkins { get; set; } = new();

        /// <summary>
        /// Gets or sets the health points left (from rules version 6): null in an older run, which has none.
        /// </summary>
        public int? Hp { get; set; }

        /// <summary>
        /// Gets or sets the poison, burn or freeze it has, null without one.
        /// </summary>
        public PokelolAilment? Ailment { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether its extra items may be chosen again: from the game that records its second build to
        /// its next one (from rules version 6).
        /// </summary>
        public bool ExtraItemsOpen { get; set; }

        /// <summary>
        /// Gets or sets the region slug (Riot Universe), null while unknown or for a champion without one: what the weather does to it goes by it.
        /// </summary>
        public string? Region { get; set; }

        /// <summary>
        /// Gets or sets the item it holds (from rules version 6), null without one.
        /// </summary>
        public PokelolHeldItem? Held { get; set; }

        /// <summary>
        /// Gets or sets what its grave says, written once from what it lived when it falls.
        /// </summary>
        public string? Epitaph { get; set; }

        /// <summary>
        /// Gets or sets the flowers other players left on its grave, one each.
        /// </summary>
        public List<PokelolFlower> Flowers { get; set; } = new List<PokelolFlower>();

        /// <summary>
        /// Gets or sets the game in which the champion it fell to was avenged on, null until then.
        /// </summary>
        public int? AvengedGame { get; set; }
    }
}
