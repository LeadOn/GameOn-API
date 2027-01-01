// <copyright file="PokelolRules.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System.Collections.Generic;

    /// <summary>
    /// The rules of a run. Every value has a default (the "V2" rules) and can be tuned per run.
    /// </summary>
    public class PokelolRules
    {
        /// <summary>
        /// Gets or sets how many first games open a round on wins rather than on LP.
        /// </summary>
        public int PlacementGames { get; set; } = 5;

        /// <summary>
        /// Gets or sets how many wins open a round during the placement games.
        /// </summary>
        public int RoundEveryWins { get; set; } = 1;

        /// <summary>
        /// Gets or sets how many LP won open a round after the placement games (losses take nothing back).
        /// </summary>
        public int RoundEveryLP { get; set; } = 100;

        /// <summary>
        /// Gets or sets a value indicating whether the first game is already a capture game.
        /// </summary>
        public bool FirstGameIsCapture { get; set; } = true;

        /// <summary>
        /// Gets or sets what a lost capture game does: lost (the round is gone) or retry (next game).
        /// </summary>
        public string CaptureLoss { get; set; } = "lost";

        /// <summary>
        /// Gets or sets the chance, in percent, that a kill drops the champion killed.
        /// </summary>
        public double KillDropChance { get; set; } = 2;

        /// <summary>
        /// Gets or sets the percent each further takedown on the same champion adds to <see cref="KillDropChance"/> in a
        /// game (the third kill on a champion rolls at the chance + 2 × this). Null on rules saved before 2026-12-12:
        /// nothing added. <see cref="PokelolRules"/> defaults leave it null; new runs get it from the rule book's defaults.
        /// </summary>
        public double? KillDropStep { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether, in a game played support, assists roll for a drop like kills do. Null on
        /// rules saved before 2026-12-12: kills only.
        /// </summary>
        public bool? SupportAssistDrops { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a champion the player does not own in League loses its affinity half as
        /// fast: one point every other game it is not played, team and PC alike. Only when the League client told which
        /// champions the account owns. Null on rules saved before 2026-12-12: one point a game for all.
        /// </summary>
        public bool? UnownedHalfDecay { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether kill drops are kept on a lost game.
        /// </summary>
        public bool DropOnDefeat { get; set; }

        /// <summary>
        /// Gets or sets the shiny odds: one new champion in N (0 for never). Same odds everywhere.
        /// </summary>
        public int ShinyOdds { get; set; } = 250;

        /// <summary>
        /// Gets or sets the team size.
        /// </summary>
        public int TeamSize { get; set; } = 6;

        /// <summary>
        /// Gets or sets how many valid games, won or lost, earn a team change.
        /// </summary>
        public int TeamChangeEvery { get; set; } = 10;

        /// <summary>
        /// Gets or sets a value indicating whether a defeat kills the champion played (before rules version 6, where it dies at 0 health points).
        /// </summary>
        public bool DefeatKills { get; set; } = true;

        /// <summary>
        /// Gets or sets the maximum level (one win, one level).
        /// </summary>
        public int MaxLevel { get; set; } = 100;

        /// <summary>
        /// Gets or sets the affinity at which a champion rests (0 for never).
        /// </summary>
        public int ObedienceLimit { get; set; } = 3;

        /// <summary>
        /// Gets or sets how many games that count a champion at its affinity limit sits out.
        /// </summary>
        public int RestGames { get; set; } = 3;

        /// <summary>
        /// Gets or sets the affinity of a new champion: 0 since 2026-12-13, 1 before (a run's stored rules keep theirs).
        /// </summary>
        public int AffinityStart { get; set; }

        /// <summary>
        /// Gets or sets the affinity of a new shiny champion (before rules version 6, where it starts like any other).
        /// </summary>
        public int AffinityShiny { get; set; } = 3;

        /// <summary>
        /// Gets or sets after how many games at 0 affinity a champion is sad (0 for never).
        /// </summary>
        public int NeglectAfter { get; set; } = 6;

        /// <summary>
        /// Gets or sets after how many games at 0 affinity a champion may leave (0 for never). With
        /// <see cref="LeaveChance"/> at 100 it leaves then for sure.
        /// </summary>
        public int LeaveAfter { get; set; } = 10;

        /// <summary>
        /// Gets or sets after how many games without being played a champion on the PC used to leave. Ignored since
        /// 2026-12-10: a champion never leaves the PC, its affinity only drops to 0 there.
        /// </summary>
        public int PcLeaveAfter { get; set; }

        /// <summary>
        /// Gets or sets the chance, in percent, that a neglected champion leaves on each game.
        /// </summary>
        public int LeaveChance { get; set; } = 100;

        /// <summary>
        /// Gets or sets the chances, in percent, that a sad champion leaves on the games before <see cref="LeaveAfter"/>:
        /// the first at <see cref="NeglectAfter"/> + 1 games at 0 affinity, the next one game later, the last one held up to
        /// <see cref="LeaveAfter"/>. Null or empty on rules saved before 2026-12-12: nothing before LeaveAfter.
        /// </summary>
        public List<int>? LeaveChances { get; set; }

        /// <summary>
        /// Gets or sets the revision of the defaults these rules were filled with (PokelolRuleBook.FillNewRules): null before
        /// 2026-12-13, 4 since. Tells an admin's defaults saved before (a new champion at 1 affinity) from a choice made since.
        /// </summary>
        public int? Revision { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the imposed build is checked at the end of each game.
        /// </summary>
        public bool CheckBuild { get; set; } = true;

        /// <summary>
        /// Gets or sets the penalty for a build not respected: none or noReward.
        /// </summary>
        public string BuildPenalty { get; set; } = "noReward";

        /// <summary>
        /// Gets or sets a value indicating whether win streaks earn bonuses.
        /// </summary>
        public bool StreakBonus { get; set; } = true;

        /// <summary>
        /// Gets or sets how many eggs can incubate at once.
        /// </summary>
        public int MaxEggs { get; set; } = 3;

        /// <summary>
        /// Gets or sets the queues the run counts (set from the mode).
        /// </summary>
        public List<int> Queues { get; set; } = new List<int> { 420 };

        /// <summary>
        /// Gets or sets how normal games earn virtual points: mmr (simulated MMR) or flat (+15/-15).
        /// </summary>
        public string NormalPoints { get; set; } = "mmr";

        /// <summary>
        /// Gets or sets a value indicating whether the shop is open.
        /// </summary>
        public bool ShopEnabled { get; set; } = true;

        /// <summary>
        /// Gets or sets the gold earned on a win.
        /// </summary>
        public int WinGold { get; set; } = 50;

        /// <summary>
        /// Gets or sets the gold earned on a loss.
        /// </summary>
        public int LossGold { get; set; } = 25;

        /// <summary>
        /// Gets or sets the gold earned per kill.
        /// </summary>
        public int KillGold { get; set; }

        /// <summary>
        /// Gets or sets the prices, by item ID: the shop's, and the merchant's for the items to hold.
        /// </summary>
        public Dictionary<string, int> Prices { get; set; } = new Dictionary<string, int>();

        /// <summary>
        /// Gets or sets how many valid games an egg's parents wait before parenting another one.
        /// </summary>
        public int EggCooldown { get; set; } = 5;

        /// <summary>
        /// Gets or sets the gold earned on top for the game's MVP.
        /// </summary>
        public int MvpGold { get; set; } = 50;

        /// <summary>
        /// Gets or sets the gold earned on top by the best player of the losing team (from rules version 6).
        /// </summary>
        public int AceGold { get; set; } = 25;

        /// <summary>
        /// Gets or sets the chance, in percent, that a game which is not a capture game carries an event (a double XP or a
        /// gold objective). Since 2026-12-13, for every run: rules stored before read the default.
        /// </summary>
        public int EventChance { get; set; } = 10;

        /// <summary>
        /// Gets or sets the share, in percent, of those events that are a double XP; the others are gold objectives.
        /// </summary>
        public int DoubleXpShare { get; set; } = 30;

        /// <summary>
        /// Gets or sets how many valid games a run waits between two trades with another player.
        /// </summary>
        public int TradeEvery { get; set; } = 5;

        /// <summary>
        /// Gets or sets the fewest games that count between two accesses to the PC (from rules version 5: a draw between this
        /// and <see cref="PcAccessMax"/>, instead of <see cref="TeamChangeEvery"/>).
        /// </summary>
        public int PcAccessMin { get; set; } = 10;

        /// <summary>
        /// Gets or sets the most games that count between two accesses to the PC (from rules version 5).
        /// </summary>
        public int PcAccessMax { get; set; } = 25;

        /// <summary>
        /// Gets or sets the chance, in percent, that Team Rocket attacks when the player arrives on a game that is not a
        /// capture game (from rules version 5; never during a theft, nor in the games after one).
        /// </summary>
        public int RocketChance { get; set; } = 5;

        /// <summary>
        /// Gets or sets the health points of a champion (from rules version 6, as everything below): it dies for good at 0.
        /// </summary>
        public int ChampionHp { get; set; } = 50;

        /// <summary>
        /// Gets or sets the health points each evolution adds, to those it has and to its maximum.
        /// </summary>
        public int EvolutionHp { get; set; } = 25;

        /// <summary>
        /// Gets or sets the health points a death costs; a critical hit costs twice as much.
        /// </summary>
        public int DeathHp { get; set; } = 2;

        /// <summary>
        /// Gets or sets what the deaths of a lost game are multiplied by.
        /// </summary>
        public int DefeatHpFactor { get; set; } = 3;

        /// <summary>
        /// Gets or sets what the deaths of a lost game are multiplied by for the best player of the losing team.
        /// </summary>
        public int AceHpFactor { get; set; } = 2;

        /// <summary>
        /// Gets or sets what the deaths of a game lost by surrendering are multiplied by.
        /// </summary>
        public int SurrenderHpFactor { get; set; } = 5;

        /// <summary>
        /// Gets or sets the chance, in percent, that a death is a critical hit.
        /// </summary>
        public int CriticalChance { get; set; } = 5;

        /// <summary>
        /// Gets or sets the chance, in percent, that a death is dodged and costs nothing.
        /// </summary>
        public int DodgeChance { get; set; } = 5;

        /// <summary>
        /// Gets or sets the chance, in percent, to be poisoned or burnt by each death to a champion who does.
        /// </summary>
        public int AilmentChance { get; set; } = 20;

        /// <summary>
        /// Gets or sets the chance, in percent, to be frozen by each death to a champion who does.
        /// </summary>
        public int FreezeChance { get; set; } = 20;

        /// <summary>
        /// Gets or sets the fewest games that count between two Pokémon Centers.
        /// </summary>
        public int CenterMin { get; set; } = 12;

        /// <summary>
        /// Gets or sets the most games that count between two Pokémon Centers.
        /// </summary>
        public int CenterMax { get; set; } = 18;

        /// <summary>
        /// Gets or sets the fewest games that count between two daycares.
        /// </summary>
        public int DaycareMin { get; set; } = 15;

        /// <summary>
        /// Gets or sets the most games that count between two daycares.
        /// </summary>
        public int DaycareMax { get; set; } = 25;

        /// <summary>
        /// Gets or sets the fewest games that count between the end of a path and the next crossroads.
        /// </summary>
        public int CrossroadsMin { get; set; } = 6;

        /// <summary>
        /// Gets or sets the most games that count between the end of a path and the next crossroads.
        /// </summary>
        public int CrossroadsMax { get; set; } = 9;

        /// <summary>
        /// Gets or sets the fewest games that count between two visits of the travelling merchant.
        /// </summary>
        public int MerchantMin { get; set; } = 15;

        /// <summary>
        /// Gets or sets the most games that count between two visits of the travelling merchant.
        /// </summary>
        public int MerchantMax { get; set; } = 20;

        /// <summary>
        /// Gets or sets the chance, in percent, that the PC is trapped when it opens.
        /// </summary>
        public int PcTrapChance { get; set; } = 5;

        /// <summary>
        /// Gets or sets what the chance of a kill drop is multiplied by when a shiny is played.
        /// </summary>
        public int ShinyDropFactor { get; set; } = 2;

        /// <summary>
        /// Gets or sets the chance of each weather, in percent, whenever the sky may change (from rules version 6): the more it
        /// weighs on a game, the rarer. The sun, the rain or the fog also come back every 3 to 5 games at the latest.
        /// </summary>
        public Dictionary<string, int> WeatherChances { get; set; } = new Dictionary<string, int>
        {
            ["sun"] = 8, ["rain"] = 8, ["fog"] = 5, ["storm"] = 6, ["snow"] = 7, ["blizzard"] = 3,
        };
    }
}
