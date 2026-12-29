// <copyright file="PokelolEngine.Migration.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <content>
    /// Explicit admin migration of an existing run to a newer rules version, step by step, so the run follows the
    /// target version's rules from then on.
    /// </content>
    public static partial class PokelolEngine
    {
        private const int MaxUpgradeReason = 200;

        /// <summary>
        /// Upgrades an existing run in place to <paramref name="targetVersion"/> (up to <see cref="CurrentVersion"/>),
        /// adapting its rules, economy, champions, pace counters, events and incubating eggs so the target version's
        /// rules apply cleanly going forward.
        /// </summary>
        /// <param name="run">Run to migrate, modified in place.</param>
        /// <param name="targetVersion">Target rules version (strictly higher than <see cref="PokelolRunState.Version"/>).</param>
        /// <param name="ctx">Engine context (traits are required only when an egg is incubating and migrating into v6).</param>
        /// <param name="reason">Optional reason written in the run's journal (at most 200 characters).</param>
        /// <returns>The list of adjustments applied, in French.</returns>
        public static List<string> UpgradeVersion(PokelolRunState run, int targetVersion, PokelolContext ctx, string? reason = null)
        {
            if (targetVersion > CurrentVersion || targetVersion < 1)
            {
                Fail($"Version de règles inconnue : {targetVersion} (version actuelle : {CurrentVersion}).");
            }

            if (targetVersion == run.Version)
            {
                Fail($"La run est déjà en version {run.Version}.");
            }

            if (targetVersion < run.Version)
            {
                Fail($"Impossible de rétrograder une run (v{run.Version} → v{targetVersion}).");
            }

            if (run.Status is "over" or "abandoned")
            {
                Fail("Impossible de migrer une run terminée ou abandonnée.");
            }

            reason = reason?.Trim();
            if (reason?.Length > MaxUpgradeReason)
            {
                Fail($"La raison tient en {MaxUpgradeReason} caractères.");
            }

            var fromVersion = run.Version;
            var changes = new List<string>();
            var toasts = new List<PokelolToast>();

            // Snapshot the previous gold economy before rewriting run.Rules so the wallet can be rescaled cleanly.
            var oldWinGold = run.Rules.WinGold;
            var oldLossGold = run.Rules.LossGold;
            var oldKillGold = run.Rules.KillGold;
            var oldMvpGold = run.Rules.MvpGold;
            var oldStreakBonus = run.Rules.StreakBonus;

            // Bring stored rules up to the target version: the newer rules take precedence.
            UpgradeRulesToVersion(run.Rules, targetVersion);
            changes.Add($"Règles alignées sur la v{targetVersion}");

            // Step into v5: remove second lives, anchor PC access cadence and drop gold-only objective format.
            if (fromVersion < RulesV5 && targetVersion >= RulesV5)
            {
                var cleared = 0;
                foreach (var c in run.Champions)
                {
                    if (c.PreEvolution is not null)
                    {
                        c.PreEvolution = null;
                        cleared++;
                    }
                }

                if (cleared > 0)
                {
                    changes.Add($"{cleared} deuxième{Plural(cleared)} vie{Plural(cleared)} retirée{Plural(cleared)} (règles v5+)");
                }

                run.LastPcAccess = run.ValidGames;
                changes.Add("Compteur d’accès au PC recalé sur la partie en cours");
            }

            // Advance the version before step v6 helpers (eggs, events, hatches) read run.Version.
            run.Version = targetVersion;

            // Step into v6: rescale gold to v6 economy, initialize HP, anchor Center/Daycare counters and convert eggs.
            if (fromVersion < RulesV6 && targetVersion >= RulesV6)
            {
                var goldBefore = run.Gold;
                run.Gold = RecalculateGoldForV6(run, fromVersion, oldWinGold, oldLossGold, oldKillGold, oldMvpGold, oldStreakBonus, targetVersion);
                if (run.Gold != goldBefore)
                {
                    changes.Add($"Or recalculé pour l’économie v6 : {goldBefore} → {run.Gold}");
                }

                var aliveInitialized = 0;
                foreach (var c in run.Champions)
                {
                    c.Ailment = null;
                    if (c.Status is "alive" or "stolen" or "daycare")
                    {
                        c.Hp = run.Rules.ChampionHp;
                        aliveInitialized++;
                    }
                    else if (c.Status == "dead")
                    {
                        c.Hp = 0;
                    }
                    else
                    {
                        c.Hp = null;
                    }
                }

                if (aliveInitialized > 0)
                {
                    changes.Add($"PV initialisés à {run.Rules.ChampionHp} pour {aliveInitialized} champion{Plural(aliveInitialized)} en vie");
                }

                run.LastCenter = run.ValidGames;
                run.LastDaycare = run.ValidGames;
                run.LastPcAccess = Math.Max(run.LastPcAccess, run.ValidGames);
                run.Weather = null;
                run.Daycare = null;
                changes.Add("Compteurs Centre Pokémon, Pension et PC recalés sur la partie en cours");

                if (run.TeamChanges > 0 && run.TeamChangesOn == default)
                {
                    run.TeamChangesOn = ctx.Now;
                }

                var incubating = run.Eggs.Where(e => e.Status == "incubating").ToList();
                if (incubating.Count > 0)
                {
                    var traits = ctx.Traits ?? throw TraitsUnavailable();
                    var converted = 0;
                    var hatched = 0;
                    var lastGameNo = run.Games.LastOrDefault()?.No ?? 0;

                    foreach (var egg in incubating)
                    {
                        foreach (var parent in egg.Parents)
                        {
                            parent.Pool = EggPool(run, new[] { parent }, traits, ctx.Catalog).Pool;
                        }

                        egg.Goals = ParentGoals(egg.Parents);
                        foreach (var goal in egg.Goals)
                        {
                            var champ = GetChamp(run, goal.ParentUid);
                            if (champ is null || champ.Status is not ("alive" or "stolen" or "daycare"))
                            {
                                goal.Lost = true;
                            }
                        }

                        var heirs = egg.Parents.Where(p => egg.Goals.All(g => !g.Lost || g.ParentUid != p.Uid)).ToList();
                        egg.Roles = heirs.Select(p => p.Role).OfType<string>().Distinct().ToList();
                        egg.Regions = heirs.Select(p => p.RegionName).OfType<string>().Distinct().ToList();
                        egg.Pool = heirs.SelectMany(p => p.Pool).Distinct().OrderBy(k => k, StringComparer.Ordinal).ToList();
                        egg.CreatedOn = ctx.Now;
                        egg.CreatedGame = null;

                        if (egg.Goals.Count == 0 || egg.Goals.All(g => g.Lost))
                        {
                            Hatch(run, egg, ctx, toasts, lastGameNo);
                            hatched++;
                        }
                        else
                        {
                            converted++;
                        }
                    }

                    if (converted > 0)
                    {
                        changes.Add($"{converted} œuf{Plural(converted)} en couvaison converti{Plural(converted)} aux objectifs parents v6");
                    }

                    if (hatched > 0)
                    {
                        changes.Add($"{hatched} œuf{Plural(hatched)} sans parent disponible éclos immédiatement");
                    }
                }
            }

            // Replan a pre-v5 gold objective into a v5+ event (chest / double XP) when crossing v5.
            if (fromVersion < RulesV5 && targetVersion >= RulesV5 && run.NextEvent is { Kind: "objective" } ev && ev.Reward != "loot")
            {
                PlanNextEvent(run);
                changes.Add("Prochain événement replanifié au format v5+");
            }

            UpgradeRun(run);

            var detail = string.IsNullOrEmpty(reason) ? string.Empty : $" : {reason}";
            Log(run, "admin", $"Run migrée des règles v{fromVersion} vers v{targetVersion} par un admin{detail}", ctx.Now);

            return changes;
        }

        // Rescales the player's current gold wallet to the v6 economy using the exact ratio between what this run's
        // counted games earned under the old rules and what those same games would have earned under v6 (falling back
        // to the WinGold ratio when the run has no counted gold-earning games yet).
        private static int RecalculateGoldForV6(
            PokelolRunState run,
            int fromVersion,
            int oldWinGold,
            int oldLossGold,
            int oldKillGold,
            int oldMvpGold,
            bool oldStreakBonus,
            int targetVersion)
        {
            if (run.Gold <= 0)
            {
                return 0;
            }

            long oldEarned = 0;
            long newEarned = 0;

            foreach (var g in run.Games.Where(g => g.Valid && g.BuildPenalty != "noReward"))
            {
                var oldStreak = g.Win && oldStreakBonus && PokelolRuleBook.StreakBonus(g.Streak, fromVersion) is { Gold: > 0 } os ? os.Gold : 0;
                var gameOld = g.Gold > 0
                    ? g.Gold
                    : (g.Win ? oldWinGold : oldLossGold) + (g.Kills * oldKillGold) + (g.Mvp ? oldMvpGold : 0);
                oldEarned += gameOld + oldStreak;

                var newStreak = g.Win && run.Rules.StreakBonus && PokelolRuleBook.StreakBonus(g.Streak, targetVersion) is { Gold: > 0 } ns ? ns.Gold : 0;
                var gameNew = (g.Win ? run.Rules.WinGold : run.Rules.LossGold)
                    + (g.Kills * run.Rules.KillGold)
                    + (g.Mvp ? run.Rules.MvpGold : 0);
                newEarned += gameNew + newStreak;
            }

            double ratio;
            if (oldEarned > 0)
            {
                ratio = Math.Clamp((double)newEarned / oldEarned, 0.0, 1.0);
            }
            else
            {
                ratio = Math.Clamp((double)run.Rules.WinGold / Math.Max(1, oldWinGold), 0.0, 1.0);
            }

            return Math.Max(0, (int)Math.Round(run.Gold * ratio, MidpointRounding.AwayFromZero));
        }

        // Brings stored rules up to the requested version (never overwriting higher-version defaults when targeting
        // an intermediate version, and delegating to FillNewRules when targeting the current version).
        private static void UpgradeRulesToVersion(PokelolRules rules, int targetVersion)
        {
            if (targetVersion >= CurrentVersion)
            {
                PokelolRuleBook.FillNewRules(rules);
                return;
            }

            var defaults = new PokelolRules();
            if (targetVersion >= RulesV3)
            {
                if (rules.LeaveChances is null)
                {
                    rules.ObedienceLimit = defaults.ObedienceLimit;
                    rules.NeglectAfter = defaults.NeglectAfter;
                    rules.LeaveChances = new List<int> { 10, 20, 50 };
                }

                rules.KillDropStep ??= 1;
                rules.SupportAssistDrops ??= true;
                rules.UnownedHalfDecay ??= true;
            }

            if (targetVersion >= RulesV4 && (rules.Revision ?? 0) < 4)
            {
                rules.AffinityStart = defaults.AffinityStart;
                rules.Revision = 4;
            }

            if (targetVersion >= RulesV5 && (rules.Revision ?? 0) < 5)
            {
                rules.EventChance = 25;
                rules.Revision = 5;
            }
        }
    }
}
