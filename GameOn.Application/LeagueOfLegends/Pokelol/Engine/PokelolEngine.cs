// <copyright file="PokelolEngine.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;

    /// <summary>
    /// The PokeLoL rule engine. Pure functions that rewrite the run they are handed: no I/O here, the caller
    /// loads the run, calls one of these, then saves. A port of the PokeLoL desktop app's engine.js.
    /// </summary>
    public static partial class PokelolEngine
    {
        /// <summary>
        /// The version of the rules a new run is created under. Only used to stamp a new run: a rule is checked against
        /// the constant of the version that brought it (<see cref="RulesV2"/>), so that a later version does not take
        /// it away from the runs created under it. Whether a run shows as outdated is <see cref="LatestMajorVersion"/>'s.
        /// </summary>
        public const int CurrentVersion = RulesV6;

        /// <summary>
        /// The last major version of the rules: a run created before it is shown as outdated (<see cref="IsOutdated"/>).
        /// A minor version (a tweak of the values, a rule the player barely notices) bumps <see cref="CurrentVersion"/>
        /// only, so the runs already going do not get flagged for it. Move it to a new version only when that one changes
        /// how a run is played.
        /// </summary>
        public const int LatestMajorVersion = RulesV6;

        /// <summary>
        /// Version 2 of the rules (2026-12-09): rests instead of whims, the whole rune page and the summoner spells
        /// imposed, items checked during the game, the defeat when the team falls (the PC does not count) and the end
        /// at Challenger. A run created before keeps going without those.
        /// </summary>
        public const int RulesV2 = 2;

        /// <summary>
        /// Version 3 of the rules (2026-12-12), a minor one, the crew's: affinity up to 3, sad from 6 games at 0 affinity then a
        /// growing chance to leave (10, 20, 50 %), drops more likely on each takedown and on a support's assists. Those
        /// live in the run's stored rules (see PokelolRuleBook.FillNewRules): the version only tells an older run apart,
        /// which keeps its own.
        /// </summary>
        public const int RulesV3 = 3;

        /// <summary>
        /// Version 4 of the rules (2026-12-13), a minor one, the crew's: a new champion starts at 0 affinity (a rule value,
        /// PokelolRuleBook.FillNewRules). For every run, whatever its version: the summoner spells are no longer imposed,
        /// a resting champion plays normally when nobody else of the team can be played (resting too, or not owned in
        /// League), and the team's order is the player's (OrderChampions). Double XP and gold objectives are back, rare
        /// (PokelolRules.EventChance), and two players' runs of one queue may trade champions (PokelolTrades).
        /// </summary>
        public const int RulesV4 = 4;

        /// <summary>
        /// Version 5 of the rules (2026-12-22), a major one: champions arrive in their base skin (a shiny in its dearest
        /// one) and evolve twice, at level 5 and at the last level, into one of the player's own skins, without a second
        /// life; objectives pay a chest holding an item rather than gold; the PC opens at random, every 8 to 14 games;
        /// Team Rocket may steal champions for a while. Those live in PokelolEngine.Adventure.cs.
        /// </summary>
        public const int RulesV5 = 5;

        /// <summary>
        /// Version 6 of the rules (2026-12-29), a major one: health points (a death costs some, more in a defeat, which no longer
        /// kills by itself), critical hits, dodges, poison, burn and freeze, the Pokémon Center, a PC that may be trapped,
        /// little gold; the second build comes at level 5 (the change of the first at level 8) and a game is played with one
        /// build, never two mixed; a shiny is a champion like another but for its kill drops and its skins; the weather and
        /// the daycare. See PokelolEngine.Health.cs, PokelolEngine.Weather.cs and PokelolEngine.Daycare.cs.
        /// </summary>
        public const int RulesV6 = 6;

        /// <summary>
        /// How many games ahead the run page announces (<see cref="UpcomingEvents"/>).
        /// </summary>
        public const int UpcomingCount = 10;

        // The PC no longer sends champions away: applied once to the runs created before.
        private const string PcFreeUpgrade = "pc-free";

        // The health points of the evolutions made before they gave any: applied once to the runs of rules version 6.
        private const string EvolutionHpUpgrade = "evolution-hp";

        // The crossroads and the merchant, met from then on: applied once to the runs of rules version 6.
        private const string JourneyUpgrade = "journey";

        private const string BaseSkinName = "Skin de base";

        // ───────────────────────── Helpers ─────────────────────────

        /// <summary>
        /// A champion's display name: its nickname with the champion between brackets, or the champion.
        /// </summary>
        /// <param name="c">Champion.</param>
        /// <returns>The display name.</returns>
        public static string Display(PokelolChampion c) => string.IsNullOrEmpty(c.Nickname) ? c.Name : $"{c.Nickname} ({c.Name})";

        /// <summary>
        /// Finds a run champion by UID.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">Champion UID.</param>
        /// <returns>The champion, or null.</returns>
        public static PokelolChampion? GetChamp(PokelolRunState run, string? uid) => run.Champions.FirstOrDefault(c => c.Uid == uid);

        /// <summary>
        /// The team's champions, in team order.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>The champions.</returns>
        public static List<PokelolChampion> TeamChamps(PokelolRunState run) => run.Team.Select(u => GetChamp(run, u)).OfType<PokelolChampion>().ToList();

        /// <summary>
        /// The PC's champions.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>The champions.</returns>
        public static List<PokelolChampion> PcChamps(PokelolRunState run) => run.Pc.Select(u => GetChamp(run, u)).OfType<PokelolChampion>().ToList();

        /// <summary>
        /// Whether a run was created before the last major version of the rules, and is shown as such. A minor
        /// version since does not count.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>True when it is.</returns>
        public static bool IsOutdated(PokelolRunState run) => run.Version < LatestMajorVersion;

        /// <summary>
        /// The team size, extra slots bought included.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>The size.</returns>
        public static int TeamSize(PokelolRunState run) => run.Rules.TeamSize + run.SlotsBought;

        /// <summary>
        /// Whether a run is live: its games count and its owner may act on it, paused included.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>True when it is.</returns>
        public static bool IsLive(PokelolRunState run) => run.Status is "active" or "paused";

        /// <summary>
        /// Whether the team can be edited now: a champion on the PC, and a free slot or a team change available.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>True when it can.</returns>
        public static bool CanEditTeam(PokelolRunState run)
            => IsLive(run)
               && PcChamps(run).Any(c => c.Status == "alive")
               && (TeamChamps(run).Count < TeamSize(run) || run.TeamChanges > 0);

        // ───────────────────────── Run creation ─────────────────────────

        /// <summary>
        /// Creates a run and draws its three starters.
        /// </summary>
        /// <param name="ctx">Engine context.</param>
        /// <param name="playerId">GameOn! player.</param>
        /// <param name="number">Run number.</param>
        /// <param name="mode">solo, flex or normal.</param>
        /// <param name="rules">Rules.</param>
        /// <param name="account">Riot account followed.</param>
        /// <param name="rank">Current rank in the mode's queue, when known.</param>
        /// <param name="mmrSeed">Absolute LP the simulated MMR of a normal run starts at, when known.</param>
        /// <returns>The new run.</returns>
        public static PokelolRunState CreateRun(PokelolContext ctx, int playerId, int number, string mode, PokelolRules? rules, PokelolAccount? account, PokelolRank? rank, int? mmrSeed)
        {
            var m = PokelolRuleBook.NormMode(mode);
            if (m == "normal")
            {
                // Normal games have no rank: virtual points start from zero.
                rank = new PokelolRank { Tier = "IRON", Division = "IV", Lp = 0 };
            }

            // A new run plays the rules added since the admin last saved theirs.
            var merged = PokelolRuleBook.Sanitize(PokelolRuleBook.FillNewRules(rules ?? PokelolRuleBook.DefaultRules()), m);
            var abs = PokelolRanks.AbsLp(rank);

            // Already Challenger: the tier stays and the points are simulated, there is no higher tier to end on.
            var simulated = m != "normal" && PokelolRanks.NormTier(rank?.Tier) == "CHALLENGER";

            return new PokelolRunState
            {
                PlayerId = playerId,
                Number = number,
                Mode = m,
                Status = "starter",
                CreatedOn = ctx.Now,
                Account = account,
                Rules = merged,
                StarterOptions = DrawStarters(ctx, 3, merged),
                Rank = rank,
                PeakAbs = abs,
                StartAbs = abs,
                Mmr = m == "normal" ? Math.Max(0, mmrSeed ?? 0) : (simulated ? abs : null),
                MmrSeeded = (m == "normal" && mmrSeed is not null) || simulated,
                SimulatedLp = simulated,
                Version = CurrentVersion,
                Upgrades = new List<string> { PcFreeUpgrade },
            };
        }

        /// <summary>
        /// Draws a skin for a new champion: the base skin or one the player owns. Until the owned skins are
        /// known, the base skin is kept as pending and drawn as soon as they are.
        /// </summary>
        /// <param name="owned">Owned skins, null when unknown.</param>
        /// <param name="meta">Champion.</param>
        /// <param name="rng">Random source in [0, 1).</param>
        /// <returns>Skin number, name and whether it is still pending.</returns>
        public static (int Num, string Name, bool Pending) RollSkin(Dictionary<string, List<int>>? owned, DataDragonChampion? meta, Func<double> rng)
        {
            if (owned is null)
            {
                return (0, BaseSkinName, true);
            }

            var mine = meta is not null && owned.TryGetValue(meta.Key, out var nums) ? nums : new List<int>();
            var pool = new List<(int Num, string Name)> { (0, BaseSkinName) };
            pool.AddRange((meta?.RealSkins ?? Enumerable.Empty<DataDragonSkin>()).Where(s => mine.Contains(s.Num)).Select(s => (s.Num, s.Name)));
            var pick = pool[Math.Min(pool.Count - 1, (int)Math.Floor(rng() * pool.Count))];
            return (pick.Num, pick.Name, false);
        }

        /// <summary>
        /// The items held during the game, against the build (desktop app, every 15 s or so): a warning only. The game
        /// is judged on the items it ends with (the build check), so an item outside the build changed before the end
        /// costs nothing. Version 2 runs only.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="played">Champion played, from the team.</param>
        /// <param name="gameId">Riot game ID.</param>
        /// <param name="gameTime">Game time, in seconds.</param>
        /// <param name="items">Items held.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>The warning to show, null when the build is respected or not checked.</returns>
        public static PokelolLiveItemWarning? CheckLiveItems(PokelolRunState run, PokelolChampion played, string gameId, int gameTime, List<int> items, DataDragonCatalog catalog)
        {
            if (run.Version < RulesV2 || !run.Rules.CheckBuild || PokelolRuleBook.IsPrivileged(run, played.Shiny) || !played.Kit.Recorded || (run.Version < RulesV6 && played.Kit.Items.Count < 6) || catalog.Items.Count == 0)
            {
                return null;
            }

            if (run.LiveCheck is null || run.LiveCheck.GameId != gameId)
            {
                run.LiveCheck = new PokelolLiveCheck { GameId = gameId };
            }

            var check = run.LiveCheck;
            var done = PokelolArchetypes.FinishedOf(WithoutObjectiveItem(items, played, NextIsCapture(run) ? null : run.NextEvent), catalog);
            var one = run.Version >= RulesV6 ? PlayedKit(played, done, catalog) : null;
            var bad = one?.Items.Count < 6
                ? new List<int>()
                : ItemsOutside(done, one is not null ? new[] { one.Items } : new[] { played.Kit.Items, played.Kit2?.Items ?? new List<int>() }, played.ExtraItems, catalog);
            check.BadItems = bad;
            check.BadSince = bad.Count == 0 ? null : check.BadSince ?? gameTime;
            if (bad.Count == 0)
            {
                return null;
            }

            return new PokelolLiveItemWarning
            {
                Items = bad.ToList(),
                Names = bad.Select(id => catalog.Item(id)?.Name ?? id.ToString()).ToList(),
            };
        }

        /// <summary>
        /// Owned skins finally known: only the champions still pending draw theirs, the others keep their skin.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="ctx">Engine context, owned skins set.</param>
        /// <returns>How many skins were drawn.</returns>
        public static int ApplyOwnedSkins(PokelolRunState run, PokelolContext ctx)
        {
            var changed = 0;
            double Rng() => ctx.Rng.NextDouble();

            foreach (var c in run.Champions.Where(c => c.Status == "alive" && c.SkinPending))
            {
                (c.SkinNum, c.SkinName, c.SkinPending) = RollSkin(ctx.OwnedSkins, ctx.Catalog.ChampionByKey(c.Key), Rng);
                changed++;
            }

            foreach (var o in run.StarterOptions.Where(o => o.SkinPending))
            {
                (o.SkinNum, o.SkinName, o.SkinPending) = RollSkin(ctx.OwnedSkins, ctx.Catalog.ChampionByKey(o.Key), Rng);
                changed++;
            }

            foreach (var w in run.Wheels.Where(w => w.Status == "spun" && w.Result is not null && w.Result.SkinPending && w.Winner is not null))
            {
                var r = w.Result!;
                (r.SkinNum, r.SkinName, r.SkinPending) = RollSkin(ctx.OwnedSkins, ctx.Catalog.ChampionByKey(w.Candidates[w.Winner!.Value].Key), Rng);
                changed++;
            }

            return changed;
        }

        /// <summary>
        /// Picks one of the three starters.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="index">Starter index.</param>
        /// <param name="nickname">Nickname given.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome ChooseStarter(PokelolRunState run, int index, string? nickname, DateTime now)
        {
            if (run.Status != "starter")
            {
                Fail("Le starter a déjà été choisi.");
            }

            if (index < 0 || index >= run.StarterOptions.Count)
            {
                Fail("Starter introuvable.");
            }

            var opt = run.StarterOptions[index];
            var ch = MakeChampion(run, opt, "starter", nickname, now, 0);
            run.Team.Add(ch.Uid);
            run.Status = "active";
            run.StartedOn = now;
            run.StarterOptions = new List<PokelolStarterOption>();

            var outcome = new PokelolOutcome();
            Log(run, "run_start", "L’aventure commence", now);
            Log(run, "starter", $"{Display(ch)} rejoint l’équipe en starter{(ch.Shiny ? " ✦ SHINY" : string.Empty)}", now, champ: ch.Uid);
            if (run.Rank is not null)
            {
                GrantBadges(run, run.Rank, now, true, null, null);
            }

            if (run.Rules.FirstGameIsCapture)
            {
                OpenRound(run, null, outcome.Toasts, now, "Premier round : la 1re game est une game de capture");
            }

            PlanNextEvent(run);
            return outcome;
        }

        /// <summary>
        /// Rank known after the run was created (no game yet): the run adopts it.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="rank">Rank.</param>
        /// <param name="now">Current time.</param>
        public static void SetRank(PokelolRunState run, PokelolRank rank, DateTime now)
        {
            var tier = PokelolRanks.NormTier(rank.Tier);
            if (tier is null || run.Mode == "normal")
            {
                return;
            }

            run.Rank = new PokelolRank { Tier = tier, Division = rank.Division, Lp = rank.Lp };
            var a = PokelolRanks.AbsLp(run.Rank);
            run.PeakAbs = Math.Max(run.PeakAbs ?? a ?? 0, a ?? 0);
            if (run.Games.Count == 0)
            {
                run.StartAbs = a;
                if (run.Version >= RulesV2 && tier == "CHALLENGER" && !run.SimulatedLp)
                {
                    run.SimulatedLp = true;
                    run.Mmr = a;
                    run.MmrSeeded = true;
                }
            }

            if (run.Status != "starter")
            {
                GrantBadges(run, run.Rank, now, run.Games.Count == 0, null, null);
            }
        }

        /// <summary>
        /// Seeds the simulated MMR of a normal run from a real rank, as long as no game was played.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="seed">Absolute LP.</param>
        /// <returns>True when the MMR moved.</returns>
        public static bool SeedMmr(PokelolRunState run, int seed)
        {
            if (run.Mode != "normal" || run.MmrSeeded || run.Games.Count > 0 || run.Status is "over" or "abandoned")
            {
                return false;
            }

            run.Mmr = seed;
            run.MmrSeeded = true;
            return true;
        }

        // ───────────────────────── Applying a game ─────────────────────────

        /// <summary>
        /// Applies a finished game to the run.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="g">Normalised game.</param>
        /// <param name="ctx">Engine context.</param>
        /// <returns>The outcome: skipped, or the game recorded.</returns>
        public static PokelolOutcome ApplyGame(PokelolRunState run, PokelolNormalizedGame g, PokelolContext ctx)
        {
            var now = ctx.Now;
            var gid = g.GameId;
            var outcome = new PokelolOutcome();
            if (run.Processed.Contains(gid) || run.Ignored.Contains(gid))
            {
                outcome.Skipped = "déjà traitée";
                return outcome;
            }

            if (!IsLive(run))
            {
                outcome.Skipped = "run inactive";
                return outcome;
            }

            if (g.QueueId is not null && run.Rules.Queues.Count > 0 && !run.Rules.Queues.Contains(g.QueueId.Value))
            {
                outcome.Skipped = "file ignorée";
                return outcome;
            }

            if (run.StartedOn is not null && g.EndedOn < run.StartedOn)
            {
                outcome.Skipped = "avant la run";
                return outcome;
            }

            if (run.ActiveSince is not null && g.EndedOn < run.ActiveSince)
            {
                outcome.Skipped = "run mise de côté";
                return outcome;
            }

            if (g.Remake)
            {
                // A remake is neither a win nor a loss: the game does not exist for the run.
                run.Ignored.Add(gid);
                var capture = NextIsCapture(run);
                var minutes = (int)Math.Round(g.Duration / 60.0);
                Log(run, capture ? "capture_postponed" : "info", $"Remake ignoré ({minutes} min) : ni victoire ni défaite{(capture ? ". La game de capture est reportée à la prochaine game" : string.Empty)}", now);
                outcome.Toasts.Add(Toast(capture ? "capture" : "info", "Remake", capture ? "Game ignorée. La game de capture est reportée à la prochaine game" : "Game ignorée : ni victoire ni défaite"));
                outcome.Skipped = "remake";
                outcome.Remake = true;
                return outcome;
            }

            var catalog = ctx.Catalog;
            var hasItems = catalog.Items.Count > 0;
            var meMeta = catalog.ChampionByKey(g.Me.ChampionKey);
            var no = run.Games.Count + 1;
            var nemesis = Nemesis(run);
            LearnRegions(run, ctx.Traits);

            var enemies = g.Enemies.Select(e =>
            {
                var m = catalog.ChampionByKey(e.ChampionKey);
                return new PokelolEnemy
                {
                    Key = e.ChampionKey,
                    Id = m?.Id,
                    Name = m?.Name ?? "?",
                    KillsByMe = e.KillsByMe,
                    AssistsByMe = e.AssistsByMe,
                    KilledMe = e.KilledMe,
                    Items = e.Items.ToList(),
                    Perks = e.Perks,
                    Build = PokelolArchetypes.ClassifyItems(e.Items, catalog) ?? (m is not null ? PokelolArchetypes.ChampionBuild(m, () => 0) : null),
                    Position = string.IsNullOrEmpty(e.Position) ? null : e.Position,
                };
            }).ToList();

            var rec = new PokelolGameRecord
            {
                No = no,
                GameId = gid,
                MatchId = g.MatchId,
                EndedOn = g.EndedOn,
                Duration = g.Duration,
                QueueId = g.QueueId,
                ChampionKey = g.Me.ChampionKey,
                ChampionId = meMeta?.Id,
                ChampionName = meMeta?.Name ?? "?",
                Win = g.Me.Win,
                Surrender = g.Surrender,
                AfkTeammate = g.AfkTeammate,
                Kills = g.Me.Kills,
                Deaths = g.Me.Deaths,
                Assists = g.Me.Assists,
                Cs = g.Me.Cs,
                Damage = g.Me.Damage,
                Vision = g.Me.Vision,
                Items = g.Me.Items.ToList(),
                Perks = g.Me.Perks,
                Position = string.IsNullOrEmpty(g.Me.Position) ? null : g.Me.Position,
                Enemies = enemies,
                LpDelta = g.LpDelta,
                Mvp = g.Mvp,
                Ace = g.Ace,
            };

            var opp = rec.Position is not null ? enemies.FirstOrDefault(e => e.Position == rec.Position) : null;
            rec.Opponent = opp is not null ? new PokelolChampionRef { Key = opp.Key, Id = opp.Id, Name = opp.Name } : null;
            var killer = enemies.OrderByDescending(e => e.KilledMe).FirstOrDefault();
            rec.Killer = killer is not null && killer.KilledMe > 0 ? new PokelolChampionRef { Key = killer.Key, Id = killer.Id, Name = killer.Name } : rec.Opponent;
            rec.Opponent ??= rec.Killer;

            run.Processed.Add(gid);
            run.Games.Add(rec);

            // The items checked during this game (desktop app) only warned: the build check below judges the items
            // the game ended with. Forgotten once the game is in.
            if (run.LiveCheck?.GameId == gid)
            {
                run.LiveCheck = null;
            }

            var tierBefore = PokelolRanks.NormTier(run.Rank?.Tier);

            // The rank is always followed, even through a game that does not count. A ranked game whose LP Riot has not
            // given yet counts all the same: its LP and what they bring are settled later (SettleLp).
            if (g.LpPending && run.Mode != "normal" && !run.SimulatedLp)
            {
                rec.LpPending = true;
            }
            else
            {
                ApplyRank(run, g.RankAfter, rec, now, outcome.Toasts, g.SeasonReset);
            }

            // Does the game count? Off the team or the run paused: no, unless nobody of the team could be picked.
            PokelolChampion? played = null;
            var launchedOn = LaunchedOn(g);
            var ownBan = run.LiveSkins?.GameId == gid ? run.LiveSkins.OwnBan : null;
            var gone = run.Version >= RulesV6 ? PokelolRuleBook.Unpickable(g.EnemyBans.Union(g.Taken), g.TeamBans, ownBan) : null;
            if (run.Status == "paused")
            {
                rec.Valid = false;
                rec.InvalidReason = "Run en pause";
            }
            else
            {
                // A champion left at the daycare while its game was going on plays it all the same.
                played = TeamChamps(run).FirstOrDefault(c => c.Key == rec.ChampionKey && (c.Status == "alive" || (c.Status == "daycare" && launchedOn < run.Daycare?.On)));
                if (played is null && PokelolRuleBook.MustPlayOffTeam(run, ctx.OwnedChampions, gone))
                {
                    rec.OffTeam = string.Join(", ", TeamChamps(run).Where(c => c.Status == "alive").Select(c => $"{Display(c)} ({WhyNotPicked(c, g, ctx.OwnedChampions)})"));
                }
                else if (played is null)
                {
                    var inPc = PcChamps(run).FirstOrDefault(c => c.Key == rec.ChampionKey);
                    var away = TeamChamps(run).FirstOrDefault(c => AwayText(c) is not null && c.Key == rec.ChampionKey);
                    rec.Valid = false;
                    rec.InvalidReason = away is not null ? $"{Display(away)} {AwayText(away)}" : inPc is not null ? $"{Display(inPc)} est au PC, pas dans l’équipe" : $"{rec.ChampionName} n’est pas dans l’équipe";
                    rec.InvalidReason += GivenUpText(run, ctx.OwnedChampions, gone, g.TeamBans, ownBan);
                }
                else if (PokelolRuleBook.IsBlocked(run, played, ctx.OwnedChampions, gone))
                {
                    // At its affinity limit it rests, and it may be frozen: it cannot be played until the games without it
                    // are done, as long as someone else of the team can be.
                    rec.Valid = false;
                    rec.InvalidReason = OutText(played);
                    played = null;
                }
                else if (run.Rules.CheckBuild && !PokelolRuleBook.IsPrivileged(run, played.Shiny) && !played.Kit.Recorded)
                {
                    // The imposed build must be known BEFORE the game: without it nothing is judged and the game does not count.
                    rec.Valid = false;
                    rec.InvalidReason = $"le build de {Display(played)} n’était pas encore fixé";
                    played = null;
                }
            }

            if (!rec.Valid)
            {
                Log(run, "warning", $"Game #{no} ne compte pas : {rec.InvalidReason}", now, no, win: rec.Win);
                outcome.Toasts.Add(Toast("warn", "La game ne compte pas", rec.InvalidReason ?? string.Empty));
                CheckChallenger(run, tierBefore, rec, now, outcome.Toasts);
                outcome.Game = rec;
                return outcome;
            }

            // ── A game that counts: with a champion of the team, or without when none could be picked (OffTeam) ──
            rec.Uid = played?.Uid;
            var name = played is null ? rec.ChampionName : Short(played);
            var art = played?.ChampionId ?? rec.ChampionId;

            // What happens in this game: the capture game, or the event planned after the previous one.
            rec.Event = EventOf(run, launchedOn);
            rec.Capture = rec.Event?.Kind == "capture";
            run.ValidGames++;
            rec.Placement = run.ValidGames <= run.Rules.PlacementGames;

            // Whether this capture game uses up an open round: a placement game is a capture game without one, and
            // losing it has no round to lose or to retry.
            var roundUsed = RoundsFor(run, launchedOn) > 0;
            if (roundUsed)
            {
                run.Rounds.Pending--;
            }

            var sky = SkyOf(run, launchedOn);
            rec.Weather = sky?.Kind;
            rec.Region = RegionEffect(run, played, launchedOn);
            rec.Held = HeldIn(played, launchedOn);
            var path = PathOf(run, g);
            rec.Path = path?.Kind;
            rec.Trial = played is null ? null : MeetMonster(path, g);
            LoseTeamChanges(run, g, no, now);
            CloseDaycare(run, g, no, now);
            PassCrossroads(run, g, no, now);
            rec.Autofill = sky is { Kind: "fog" } && Follows(g, sky.On) && run.LiveSkins?.GameId == gid ? run.LiveSkins.Autofill : null;

            foreach (var e in enemies.Where(e => !run.Faced.Contains(e.Key)))
            {
                run.Faced.Add(e.Key);
            }

            if (played is not null)
            {
                RecordStats(played, rec);

                // Imposed build: items and runes, then the items kept too long during the game
                if (hasItems)
                {
                    CheckKit(run, played, rec, catalog, now, outcome.Toasts);
                }
            }
            else
            {
                Log(run, "info", $"Personne de l’équipe n’était jouable : {rec.OffTeam}. La game avec {name} compte, sans niveau", now, no);
                outcome.Toasts.Add(Toast("info", "Game hors équipe", $"Personne de l’équipe n’était jouable : la game avec {name} compte, sans niveau.", art));
            }

            var penalty = rec.BuildCheck is not null && !rec.BuildCheck.Ok ? run.Rules.BuildPenalty : "none";
            rec.BuildPenalty = penalty;
            var unfilled = IgnoredFog(rec);
            var rewarded = penalty != "noReward" && !unfilled;
            if (unfilled)
            {
                Log(run, "warning", "Brouillard ignoré : la game n’a pas été jouée en Remplissage, elle ne rapporte rien", now, no, rec.Uid);
                outcome.Toasts.Add(Toast("warn", "Brouillard ignoré", "Pas de Remplissage : la game compte, mais ne rapporte rien.", art));
            }

            // Experience, in halves of a level: a win is one level, plus one in a double XP game and one more for the MVP. From rules
            // version 6 a defeat is one level too for the best of the losers, half of one for the others; the weather and the
            // Dojo add or take a half.
            if (played is not null && rewarded && (rec.Win || run.Version >= RulesV6) && played.Level < run.Rules.MaxLevel)
            {
                var doubleXp = rec.Win && rec.Event?.Kind == "doubleXp";
                var more = rec.Win ? HalvesMore(rec) : rec.Ace ? 0 : -1;
                var halves = 2 + (doubleXp ? 2 : 0) + (rec.Mvp ? 2 : 0) + more;
                var from = played.Level;
                rec.HalfLevel = halves % 2 == 1;
                var perks = Learn(run, played, halves, now, no);
                rec.Xp = played.Level - from;
                if (rec.Xp == 0)
                {
                    outcome.Toasts.Add(Toast("level", $"{Short(played)} : expérience +50 %", rec.Win ? "Trempé : la victoire ne remplit que la moitié de sa barre d’expérience" : "Une défaite remplit la moitié de sa barre d’expérience", played.ChampionId));
                }
                else
                {
                    rec.LevelUp = played.Level;
                    var why = string.Join(" et ", new[] { doubleXp ? "Double XP" : null, rec.Mvp ? "MVP" : null, more > 0 && rec.Path == "dojo" ? "Dojo" : null, rec.Region?.Id == "learn" ? "soleil de Shurima" : null }.OfType<string>());
                    var head = rec.Xp > 1 ? $"+{rec.Xp} niveaux{(why.Length > 0 ? $" ({why})" : string.Empty)}" : halves == 1 ? "Barre d’expérience remplie" : halves % 2 == 1 && why.Length > 0 ? $"Une demi-barre en plus ({why})" : rec.Win ? null : "ACE : un niveau entier";
                    var text = string.Join(" · ", new[] { head }.Concat(perks).OfType<string>());
                    outcome.Toasts.Add(Toast("level", $"{Short(played)} niveau {played.Level}", text.Length > 0 ? text : "Niveau supérieur", played.ChampionId));
                }
            }

            if (rec.Win && rewarded)
            {
                ShareExperience(run, rec, now);
            }

            // Streak and bonuses
            run.Streak = rec.Win ? run.Streak + 1 : 0;
            run.BestStreak = Math.Max(run.BestStreak, run.Streak);
            rec.Streak = run.Streak;
            if (rec.Win && run.Rules.StreakBonus && !unfilled)
            {
                ApplyStreakBonus(run, rec, ctx, outcome.Toasts);
            }

            if (rec.Win)
            {
                run.WinsTotal++;
            }

            // Team changes: when the PC opens, won or lost. A trap springs once the game is settled (SpringTrap).
            var opens = PcOpens(run);
            var trapped = opens && PcIsTrapped(run);
            if (opens && !trapped)
            {
                OpenPc(run, rec, now, outcome.Toasts);
            }

            // Gold
            if (run.Rules.ShopEnabled && rewarded)
            {
                rec.Gold = (rec.Win ? run.Rules.WinGold : run.Rules.LossGold) + (rec.Kills * run.Rules.KillGold);
                var (best, bonus) = rec.Mvp ? ("MVP de la game", run.Rules.MvpGold) : rec.Ace && run.Version >= RulesV6 ? ("ACE de la défaite", run.Rules.AceGold) : (string.Empty, 0);
                if (bonus > 0)
                {
                    rec.Gold += bonus;
                    Log(run, "mvp", $"{best} avec {name} : +{bonus} or", now, no, rec.Uid);
                    outcome.Toasts.Add(Toast("level", $"{best} !", $"+{bonus} or pour la boutique", art));
                }

                if (rec.Win)
                {
                    rec.Gold += (rec.Held == "amuletCoin" ? AmuletGold : 0) + (rec.Region?.Id == "gold" ? LikedGold : 0);
                }

                run.Gold += rec.Gold;
            }

            FaceNemesis(run, nemesis, rec, rewarded, now, outcome.Toasts);

            // The game's objective: a chest when it is met, shop gold before rules version 5
            if (rec.Event is { Kind: "objective" } ev)
            {
                ev.Done = PokelolRuleBook.ObjectiveMet(ev, rec, g);
                if (ev.Done == true && ev.Reward == "loot" && rewarded)
                {
                    EarnLoot(run, ev, rec, art, now, outcome.Toasts);
                }
                else if (ev.Done == true && run.Rules.ShopEnabled && rewarded && ev.Gold > 0)
                {
                    rec.Gold += ev.Gold;
                    run.Gold += ev.Gold;
                    Log(run, "objective", $"Objectif réussi : {ev.Label} (+{ev.Gold} or)", now, no, rec.Uid);
                    outcome.Toasts.Add(Toast("capture", "Objectif réussi !", $"{ev.Label} · +{ev.Gold} or", art));
                }
                else
                {
                    Log(run, "objective", $"Objectif {(ev.Done == true ? $"réussi, sans récompense ({(unfilled ? "brouillard ignoré" : "build non respecté")})" : "raté")} : {ev.Label}", now, no, rec.Uid);
                }
            }

            Log(run, rec.Win ? "victory" : "defeat", $"{(rec.Win ? "Victoire" : "Défaite")} avec {name} ({rec.Kills}/{rec.Deaths}/{rec.Assists})", now, no, rec.Uid);

            // Affinity: the team's, then the PC's, which only cools down
            UpdateAffinity(run, rec, ctx.OwnedChampions, now, outcome.Toasts);
            PcAffinity(run, rec, ctx.OwnedChampions);

            // From rules version 6 the deaths cost health points. Before, a defeat is a death: one life, shiny included.
            if (run.Version >= RulesV6)
            {
                Thaw(run, rec, now);
                if (played is not null)
                {
                    TakeDamage(run, played, rec, now, outcome.Toasts);
                }

                Burn(run, rec, now, outcome.Toasts);
            }
            else if (!rec.Win && run.Rules.DefeatKills && played?.PreEvolution is not null)
            {
                // An evolved champion has a second life: it goes back to what it was before evolving, at level 1.
                Devolve(run, played, rec, now, outcome.Toasts);
            }
            else if (!rec.Win && run.Rules.DefeatKills && played is not null)
            {
                Fall(run, played, "defeat", rec, now, outcome.Toasts);
            }

            // Kill drops: a chance per takedown (the rules), with the exact build of the player killed
            if ((rec.Win || run.Rules.DropOnDefeat) && !unfilled)
            {
                KillDrops(run, rec, g, played, ctx, outcome.Toasts);
            }

            if (run.LiveSkins?.GameId == rec.GameId)
            {
                run.LiveSkins = null;
            }

            // Capture game: won, a wheel of champions never faced; lost, the round is gone (or retried)
            if (rec.Capture)
            {
                if (rec.Win && !unfilled)
                {
                    BuildWheel(run, rec, catalog, outcome.Toasts, now);
                }
                else if (!roundUsed)
                {
                    // A placement game lost without a round open: the capture is gone, but no round was, so nothing is
                    // retried either — the next placement game is a capture game anyway.
                    rec.CaptureResult = "lost";
                    Log(run, "capture_lost", "Game de placement perdue : pas de capture", now, no);
                    outcome.Toasts.Add(Toast("warn", "Game de placement perdue", "Pas de capture cette fois"));
                }
                else if (run.Rules.CaptureLoss == "retry")
                {
                    run.Rounds.Pending++;
                    rec.CaptureResult = "postponed";
                    Log(run, "capture_postponed", "Game de capture perdue : on retente à la prochaine game", now, no);
                }
                else
                {
                    rec.CaptureResult = "lost";
                    Log(run, "capture_lost", "Game de capture perdue : round perdu", now, no);
                    outcome.Toasts.Add(Toast("warn", "Game de capture perdue", "Le round est perdu"));
                }
            }

            // Rounds: on each win during the placements (each placement game is a capture game anyway, so only the
            // round of the last one is left for the game after), then every RoundEveryLP won (LpRounds)
            if (rec.Placement)
            {
                if (rec.Win)
                {
                    run.Rounds.PlacementWins++;
                    if (run.Rounds.PlacementWins % Math.Max(1, run.Rules.RoundEveryWins) == 0)
                    {
                        OpenRound(run, rec, outcome.Toasts, now, null);
                    }
                }

                if (run.ValidGames == run.Rules.PlacementGames)
                {
                    Log(run, "info", $"Fin des placements de la run : un round tous les {run.Rules.RoundEveryLP} LP gagnés", now, no);
                }
            }

            LpRounds(run, rec, outcome.Toasts, now);
            EggsProgress(run, rec, launchedOn, ctx, outcome.Toasts);
            CheckChallenger(run, tierBefore, rec, now, outcome.Toasts);
            RocketEnds(run, rec, now, outcome.Toasts);
            WalkPath(run, rec, path, now, outcome.Toasts);
            if (run.Version >= RulesV6 && CenterWait(run) <= 0)
            {
                ReachCenter(run, rec, now, outcome.Toasts);
            }

            DaycarePasses(run, rec, launchedOn, g.EndedOn, now, outcome.Toasts);

            if (trapped)
            {
                SpringTrap(run, rec, ctx.OwnedChampions, now, outcome.Toasts);
            }

            CheckRunOver(run, ctx.OwnedChampions, now, outcome.Toasts);

            // Nobody is met any more on the way of a run that just ended.
            MerchantPasses(run, rec, path, launchedOn, now, outcome.Toasts);
            ReachCrossroads(run, rec, now, outcome.Toasts);
            PlanNextEvent(run);
            RocketStrikes(run, rec, ctx.OwnedChampions, now, outcome.Toasts);
            TurnWeather(run, rec, now, outcome.Toasts);
            outcome.Game = rec;
            return outcome;
        }

        /// <summary>
        /// Settles the LP of a game counted before Riot gave them (<see cref="PokelolGameRecord.LpPending"/>): the rank, the
        /// LP of the champion played, the rounds they open, the badges and Challenger, as if they had come with the game.
        /// Games are settled in their order, each from the rank the one before left. Challenger wins the run even when a
        /// later game lost it, or when it was set aside, before these LP came; a run its player archived stays archived.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="rec">The game, still awaiting its LP.</param>
        /// <param name="lpDelta">The LP won or lost, when pinned on the game.</param>
        /// <param name="rankAfter">The rank after the game, when known; neither leaves the rank where it was.</param>
        /// <param name="now">Current time.</param>
        /// <param name="seasonReset">True when a ranked season reset occurred since the run's previous rank.</param>
        /// <returns>The outcome (its toasts).</returns>
        public static PokelolOutcome SettleLp(PokelolRunState run, PokelolGameRecord rec, int? lpDelta, PokelolRank? rankAfter, DateTime now, bool seasonReset = false)
        {
            var outcome = new PokelolOutcome();
            if (!rec.LpPending)
            {
                return outcome;
            }

            rec.LpPending = false;
            rec.LpDelta = lpDelta;
            var tierBefore = PokelolRanks.NormTier(run.Rank?.Tier);
            ApplyRank(run, rankAfter, rec, now, outcome.Toasts, seasonReset);

            var played = rec.Uid is not null ? run.Champions.FirstOrDefault(c => c.Uid == rec.Uid) : null;
            played?.Stats.Lp += rec.LpDelta ?? 0;
            if (rec.Valid && IsLive(run))
            {
                LpRounds(run, rec, outcome.Toasts, now);
            }

            CheckChallenger(run, tierBefore, rec, now, outcome.Toasts, settled: true);
            PlanNextEvent(run);
            outcome.Game = rec;
            return outcome;
        }

        /// <summary>
        /// A game played in another queue than the run's: ignored, and flagged once.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="gameId">Riot game ID.</param>
        /// <param name="queueId">Queue.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome IgnoreGame(PokelolRunState run, string gameId, int? queueId, DateTime now)
        {
            var outcome = new PokelolOutcome();
            if (run.Processed.Contains(gameId) || run.Ignored.Contains(gameId))
            {
                return outcome;
            }

            run.Ignored.Add(gameId);
            var where = queueId is not null && PokelolRuleBook.QueueFr.TryGetValue(queueId.Value, out var name) ? name : $"file {queueId}";
            var mode = PokelolRuleBook.ModeLabel(run.Mode);
            Log(run, "info", $"Game en {where} ignorée : la run se joue en {mode}", now);
            outcome.Toasts.Add(Toast("info", "Game ignorée", $"{where} : la run se joue en {mode}"));
            return outcome;
        }

        /// <summary>
        /// Brings the run back to the snapshot taken before the last game, and keeps that game from coming back.
        /// </summary>
        /// <param name="restored">Run as it stood before the last game.</param>
        /// <param name="lastGameId">The game being undone.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome AfterUndo(PokelolRunState restored, string? lastGameId, DateTime now)
        {
            if (lastGameId is not null && !restored.Ignored.Contains(lastGameId))
            {
                restored.Ignored.Add(lastGameId);
            }

            Log(restored, "info", "Dernière game annulée (elle ne sera plus synchronisée)", now);
            return new PokelolOutcome { Toasts = { Toast("info", "Game annulée", "Elle ne sera plus prise en compte") } };
        }

        // ───────────────────────── Imposed build ─────────────────────────

        /// <summary>
        /// A nickname is given on arrival or on evolving, never later from the sheet: a starter or a wheel capture is
        /// named when chosen, so a chance left open by an earlier build is closed. Idempotent.
        /// </summary>
        /// <param name="run">Run.</param>
        public static void RepairNicknames(PokelolRunState run)
        {
            foreach (var c in run.Champions.Where(c => c.RenameOpen && c.PreEvolution is null && c.EvolutionStage == 0 && c.ObtainedHow is "starter" or "wheel"))
            {
                c.RenameOpen = false;
            }
        }

        /// <summary>
        /// Brings a run read from the database up to the current engine without breaking it. Whims gave way to rests:
        /// a capricious champion calms down, one point under the limit. The PC no longer sends anyone away (once per
        /// run, so that rules edited later stay as edited). A run still in its placements plays a capture game next,
        /// whatever was planned before, and a game that is not a capture game no longer carries a double XP or a gold
        /// objective. A build holding two items that cannot be held together (one Hydra, one
        /// Spellblade…) keeps the first one: the free slot fills with the next game's item. Idempotent.
        /// </summary>
        /// <param name="run">Run.</param>
        public static void UpgradeRun(PokelolRunState run)
        {
            var limit = PokelolRuleBook.ObedienceLimitOf(run.Rules, null);
            foreach (var c in run.Champions)
            {
                // A grave dug before the epitaphs gets its own.
                c.Epitaph ??= c.Status is "dead" or "gone" ? PokelolEpitaphs.Write(run, c) : null;
                c.Stats.Mvps ??= run.Games.Count(g => g.Valid && g.Mvp && g.Uid == c.Uid);
                if (c.Whim is not null || c.WhimKit is not null)
                {
                    c.Whim = null;
                    c.WhimKit = null;
                    if (limit > 0 && c.Affinity >= limit && c.RestLeft == 0)
                    {
                        c.Affinity = limit - 1;
                    }
                }
            }

            if (!run.Upgrades.Contains(PcFreeUpgrade))
            {
                run.Rules.PcLeaveAfter = 0;
                run.Upgrades.Add(PcFreeUpgrade);
            }

            // Every run of rules version 6 follows its balance of 2026-12-30, and a champion that evolved before has the health
            // points an evolution now gives.
            if (run.Version >= RulesV6)
            {
                PokelolRuleBook.Rebalance(run.Rules);

                // A theft that was already under way when the rescue came: its game is announced like any other.
                if (run.Rocket is { } theft)
                {
                    theft.Rescue = IsRescueNext(run, theft);
                }

                // The crossroads and the merchant come as if the run had just started: not both at once on its next game.
                if (!run.Upgrades.Contains(JourneyUpgrade))
                {
                    run.Upgrades.Add(JourneyUpgrade);
                    run.LastCrossroads = run.ValidGames;
                    run.LastMerchant = run.ValidGames;
                }

                if (!run.Upgrades.Contains(EvolutionHpUpgrade))
                {
                    run.Upgrades.Add(EvolutionHpUpgrade);
                    foreach (var c in run.Champions.Where(c => c.Hp > 0))
                    {
                        c.Hp = Math.Min(MaxHp(run, c), c.Hp!.Value + (run.Rules.EvolutionHp * c.EvolutionStage));
                    }
                }
            }

            if (IsLive(run) && NextIsCapture(run) && run.NextEvent?.Kind != "capture")
            {
                run.NextEvent = PokelolRuleBook.CaptureEvent();
            }

            // Events are back since 2026-12-13, rare: a run without one planned draws its next game's (the same draw
            // on every read).
            if (IsLive(run) && run.NextEvent is null && !NextIsCapture(run))
            {
                run.NextEvent = DrawEventFor(run, run.ValidGames);
            }

            static void Exclusive(PokelolKit? kit)
            {
                if (kit is not null && kit.Items.Count > 1)
                {
                    kit.Items = PokelolBuildPool.WithoutExclusiveDuplicates(kit.Items);
                }
            }

            foreach (var c in run.Champions)
            {
                Exclusive(c.Kit);
                Exclusive(c.Kit2);
                Exclusive(c.PreEvolution?.Kit);
            }

            foreach (var o in run.StarterOptions)
            {
                Exclusive(o.Kit);
            }

            foreach (var w in run.Wheels.Where(w => w.Result is not null))
            {
                Exclusive(w.Result!.Kit);
            }
        }

        /// <summary>
        /// Archetypes stored under their former names (Critique, Létalité) take the DPM.lol ones (Crit, Lethality).
        /// "Support" alone is re-read from the items by the base builds (it needs the patch data). Idempotent.
        /// </summary>
        /// <param name="run">Run.</param>
        public static void RepairArchetypes(PokelolRunState run)
        {
            foreach (var c in run.Champions)
            {
                c.Build = PokelolArchetypes.CurrentName(c.Build);
                c.Whim = PokelolArchetypes.CurrentName(c.Whim);
                if (c.PreEvolution is not null)
                {
                    c.PreEvolution.Build = PokelolArchetypes.CurrentName(c.PreEvolution.Build);
                }
            }

            foreach (var o in run.StarterOptions)
            {
                o.Build = PokelolArchetypes.CurrentName(o.Build);
            }

            foreach (var w in run.Wheels.Where(w => w.Result is not null))
            {
                w.Result!.Build = PokelolArchetypes.CurrentName(w.Result.Build);
            }
        }

        /// <summary>
        /// Items no Rift shop sells, chosen before Data Dragon's copies from other modes were left out of the meta
        /// (2026-12-10): a copy of a Rift item (323190, the Locket of the Iron Solari at 2600 gold) becomes the Rift's
        /// (3190), another mode's own item leaves the kit, and an extra item slot holding one is free again.
        /// Idempotent.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="catalog">Data Dragon catalog; empty, nothing is done.</param>
        /// <returns>Whether anything changed.</returns>
        public static bool RepairRiftItems(PokelolRunState run, DataDragonCatalog catalog)
        {
            if (catalog.Items.Count == 0)
            {
                return false;
            }

            var changed = false;

            // Another mode's copy of a Rift item (same name, six-digit id) becomes the Rift's; anything else no Rift
            // shop sells becomes 0.
            int Rift(int id)
            {
                if (id < 10000)
                {
                    return id;
                }

                changed = true;
                var copy = catalog.Item(id);
                var rift = catalog.Item(id % 10000);
                return copy is not null && rift is { OnSummonersRift: true } && rift.Name == copy.Name ? rift.Id : 0;
            }

            void Kit(PokelolKit? kit)
            {
                if (kit is not null && kit.Items.Any(id => id >= 10000))
                {
                    kit.Items = kit.Items.Select(Rift).Where(id => id > 0).Distinct().ToList();
                }
            }

            foreach (var c in run.Champions)
            {
                Kit(c.Kit);
                Kit(c.Kit2);
                Kit(c.PreEvolution?.Kit);
                foreach (var extra in new[] { c.ExtraItems, c.PreEvolution?.ExtraItems })
                {
                    for (var i = 0; extra is not null && i < extra.Count; i++)
                    {
                        if (extra[i] >= 10000)
                        {
                            // A slot whose item turns out to be one already allowed is free again.
                            var id = Rift(extra[i]);
                            extra[i] = id > 0 && !extra.Contains(id) && !c.Kit.Items.Contains(id) ? id : 0;
                        }
                    }
                }
            }

            foreach (var o in run.StarterOptions)
            {
                Kit(o.Kit);
            }

            foreach (var w in run.Wheels.Where(w => w.Result is not null))
            {
                Kit(w.Result!.Kit);
            }

            return changed;
        }

        /// <summary>
        /// A damage support archetype (Support AP, Support AD) imposed with a build that holds no support quest item
        /// (a kill drop whose victim had not finished it): the build imposes the damage it deals instead. A build
        /// without items yet keeps its archetype, its first game fills it. Idempotent.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>Whether anything changed.</returns>
        public static bool RepairSupportArchetypes(PokelolRunState run, DataDragonCatalog catalog)
        {
            if (catalog.Items.Count == 0)
            {
                return false;
            }

            var changed = false;
            string? Fix(string? build, PokelolKit? kit)
            {
                if (kit is null || kit.Items.Count == 0)
                {
                    return build;
                }

                var fixedBuild = PokelolArchetypes.ForKit(build, kit.Items, catalog);
                changed |= fixedBuild != build;
                return fixedBuild;
            }

            foreach (var c in run.Champions)
            {
                c.Build = Fix(c.Build, c.Kit);
                if (c.PreEvolution is not null)
                {
                    c.PreEvolution.Build = Fix(c.PreEvolution.Build, c.PreEvolution.Kit);
                }
            }

            foreach (var o in run.StarterOptions)
            {
                o.Build = Fix(o.Build, o.Kit);
            }

            foreach (var w in run.Wheels.Where(w => w.Result is not null))
            {
                w.Result!.Build = Fix(w.Result.Build, w.Result.Kit);
            }

            return changed;
        }

        /// <summary>
        /// Runs written before read a death against whoever killed the most: it is read again against the lane
        /// opponent of the game it happened in. Idempotent.
        /// </summary>
        /// <param name="run">Run.</param>
        public static void RepairDeaths(PokelolRunState run)
        {
            foreach (var c in run.Champions.Where(c => c.DeathCause == "defeat" && c.DeathGame is not null))
            {
                var opponent = run.Games.FirstOrDefault(g => g.No == c.DeathGame)?.Opponent;
                if (opponent is not null)
                {
                    c.DeathAgainst = opponent;
                }
            }
        }

        /// <summary>
        /// Base build found online (one of the champion's current builds, drawn for the run): it becomes the imposed
        /// build as long as none is fixed yet.
        /// </summary>
        /// <param name="run">Run, to log on.</param>
        /// <param name="champion">Run champion, when the build is for one.</param>
        /// <param name="kit">Build.</param>
        /// <param name="archetype">Archetype imposed, or null to read it from the items (never from the position).</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <param name="now">Current time.</param>
        /// <returns>True when the build was set.</returns>
        public static bool SetBaseKit(PokelolRunState run, PokelolChampion champion, PokelolKit kit, string? archetype, DataDragonCatalog catalog, DateTime now)
        {
            if (kit.Items.Count == 0 || !ProvisionalKit(champion.Kit, champion.Stats.Games) || champion.PendingRecord is not null)
            {
                return false;
            }

            champion.Kit = Recorded(kit);
            champion.Build = PokelolArchetypes.ForKit(archetype ?? PokelolArchetypes.ClassifyItems(champion.Kit.Items, catalog) ?? champion.Build, champion.Kit.Items, catalog);
            Log(run, "build", $"{Short(champion)} : build de base fixé ({champion.Build}), joue-le au poste que tu veux", now, champ: champion.Uid);
            return true;
        }

        /// <summary>
        /// A provisional build (the memorised one, or the archetype alone): OP.GG may still replace it while the
        /// champion has not played. The build of a player killed never is, even without a finished item: its places are free.
        /// </summary>
        /// <param name="kit">Build.</param>
        /// <param name="games">Games the champion played.</param>
        /// <returns>Whether OP.GG may replace it.</returns>
        public static bool ProvisionalKit(PokelolKit? kit, int games) => kit is null || !kit.Recorded || (kit.Items.Count == 0 && kit.From != "kill") || (kit.From is "snapshot" or "archetype" && games == 0);

        /// <summary>
        /// Whether the next game that counts is a capture game: a round is open, or the run is still in its placement
        /// games, every one of which is a capture game.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>True for a capture game.</returns>
        public static bool NextIsCapture(PokelolRunState run) => run.Rounds.Pending > 0 || run.ValidGames < run.Rules.PlacementGames;

        /// <summary>
        /// What a game is worth: the capture game, or the event announced for it. The tall grass, chosen while a game was going on,
        /// makes a capture game of the next one only.
        /// </summary>
        /// <param name="run">Run, before the game is counted.</param>
        /// <param name="launchedOn">When the game started.</param>
        /// <returns>The event; null for none.</returns>
        public static PokelolGameEvent? EventOf(PokelolRunState run, DateTime launchedOn)
        {
            var rounds = RoundsFor(run, launchedOn);
            if (rounds > 0 || run.ValidGames < run.Rules.PlacementGames)
            {
                return PokelolRuleBook.CaptureEvent();
            }

            return rounds == run.Rounds.Pending ? CopyEvent(run.NextEvent) : DrawEventFor(run, run.ValidGames);
        }

        /// <summary>
        /// Why a game played off the team does not count although nobody of the team was left: a ban of the player's own.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="ownedChampions">Keys of the champions owned, null when unknown.</param>
        /// <param name="gone">What <see cref="PokelolRuleBook.Unpickable"/> keeps, null when nothing is known.</param>
        /// <param name="teamBans">Keys of the champions the player's side banned.</param>
        /// <param name="ownBan">Key of the champion the player banned, null when the desktop app did not tell.</param>
        /// <returns>The end of the sentence; empty when the bans change nothing.</returns>
        public static string GivenUpText(PokelolRunState run, ISet<string>? ownedChampions, ISet<string>? gone, IEnumerable<string> teamBans, string? ownBan)
        {
            if (gone is null || !PokelolRuleBook.MustPlayOffTeam(run, ownedChampions, gone.Union(teamBans).ToHashSet()))
            {
                return string.Empty;
            }

            var given = TeamChamps(run).Where(c => c.Status == "alive" && teamBans.Contains(c.Key) && !gone.Contains(c.Key)).Select(Short).ToList();
            return ownBan is not null
                ? $" (tu as banni {string.Join(", ", given)} toi-même)"
                : $" (ton équipe a banni {string.Join(", ", given)} : sans l’app à jour, impossible de savoir si c’est toi)";
        }

        /// <summary>
        /// What the next games that count are worth, the next one first: the capture games of the placements and of the
        /// rounds already open, the rare double XP and objectives drawn for the others, `null` for a game without one. A round opened meanwhile (by LP, or by
        /// a win in the last placement game) turns the game it falls on into a capture game. Computed on each read, never
        /// stored.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="count">How many games.</param>
        /// <returns>The events; empty for a run that is not in progress.</returns>
        public static List<PokelolGameEvent?> UpcomingEvents(PokelolRunState run, int count)
        {
            var events = new List<PokelolGameEvent?>();
            if (!IsLive(run))
            {
                return events;
            }

            for (var k = 0; k < count; k++)
            {
                // A pending round and a placement game are both used up by the next game that counts.
                if (k < run.Rounds.Pending || run.ValidGames + k < run.Rules.PlacementGames)
                {
                    events.Add(PokelolRuleBook.CaptureEvent());
                }
                else if (k == 0)
                {
                    events.Add(CopyEvent(run.NextEvent));
                }
                else
                {
                    events.Add(DrawEventFor(run, run.ValidGames + k));
                }
            }

            return events;
        }

        /// <summary>
        /// Guarantee: every champion (and every starter or wheel result offered) has a build fixed BEFORE its first
        /// game, without the network. The memorised build first; failing it, the archetype alone, whose items fill in
        /// as it plays.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="known">Memorised build of a champion key, or null.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>Whether anything changed.</returns>
        public static bool EnsureKits(PokelolRunState run, Func<string, PokelolKit?> known, DataDragonCatalog catalog)
        {
            var changed = false;
            PokelolKit? Fix(PokelolKit? kit, string? key, bool shiny, int games, ref string? build)
            {
                var upgradable = kit is not null && kit.From == "archetype" && kit.Items.Count == 0 && games == 0;
                if (PokelolRuleBook.IsPrivileged(run, shiny) || (kit is not null && (kit.Recorded || kit.Items.Count > 0) && !upgradable))
                {
                    return kit;
                }

                var found = key is null ? null : known(key);
                if (found is not null && found.Items.Count > 0)
                {
                    changed = true;
                    var fixedKit = Recorded(found);
                    fixedKit.From = "snapshot";
                    build = PokelolArchetypes.ForKit(PokelolArchetypes.ClassifyItems(fixedKit.Items, catalog) ?? build, fixedKit.Items, catalog);
                    return fixedKit;
                }

                if (upgradable)
                {
                    return kit;
                }

                changed = true;
                return new PokelolKit { From = "archetype", Recorded = true };
            }

            foreach (var o in run.StarterOptions)
            {
                var build = o.Build;
                o.Kit = Fix(o.Kit, o.Key, o.Shiny, 0, ref build);
                o.Build = build;
            }

            foreach (var w in run.Wheels.Where(w => w.Status == "spun" && w.Result is not null && w.Winner is not null))
            {
                var build = w.Result!.Build;
                w.Result.Kit = Fix(w.Result.Kit, w.Candidates[w.Winner!.Value].Key, w.Result.Shiny, 0, ref build);
                w.Result.Build = build;
            }

            foreach (var c in run.Champions.Where(c => c.Status == "alive" && c.PendingRecord is null))
            {
                var build = c.Build;
                c.Kit = Fix(c.Kit, c.Key, c.Shiny, c.Stats.Games, ref build) ?? c.Kit;
                c.Build = build;
            }

            return changed;
        }

        /// <summary>
        /// Base build for a starter offered or a wheel result: no log, the champion does not exist yet.
        /// </summary>
        /// <param name="kit">Build.</param>
        /// <param name="archetype">Archetype the build reads as, or null to classify.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <param name="build">Archetype drawn so far.</param>
        /// <returns>The build to keep and the archetype.</returns>
        public static (PokelolKit Kit, string? Build) BaseKitFor(PokelolKit kit, string? archetype, DataDragonCatalog catalog, string? build)
        {
            var recorded = Recorded(kit);
            return (recorded, PokelolArchetypes.ForKit(archetype ?? PokelolArchetypes.ClassifyItems(recorded.Items, catalog) ?? build, recorded.Items, catalog));
        }

        /// <summary>
        /// An extra item (one slot per level from 2). Final, but for the games between the one that records the second build
        /// and the champion's next (from rules version 6): the slots may then be chosen again.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">Champion UID.</param>
        /// <param name="slot">Slot index.</param>
        /// <param name="itemId">Item ID.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome SetExtraItem(PokelolRunState run, string uid, int slot, int itemId, DataDragonCatalog catalog, DateTime now)
        {
            var c = GetChamp(run, uid) ?? Fail<PokelolChampion>("Champion introuvable.");
            NotAway(c);
            if (c.Status != "alive")
            {
                Fail("Ce champion n’est plus là.");
            }

            NotPrivileged(run, c);
            var n = PokelolRuleBook.ExtraSlotsAt(c.Level);
            if (slot < 0 || slot >= n)
            {
                Fail(n > 0 ? $"Emplacement non débloqué ({n} au niveau {c.Level})." : "Le premier objet en plus se débloque au niveau 2.");
            }

            while (c.ExtraItems.Count <= slot)
            {
                c.ExtraItems.Add(0);
            }

            if (c.ExtraItems[slot] != 0 && !c.ExtraItemsOpen)
            {
                Fail("Cet emplacement est déjà pris (c’est définitif).");
            }

            if (catalog.Items.Count > 0 && !PokelolArchetypes.IsFinishedItem(itemId, catalog))
            {
                Fail("Choisis un objet fini.");
            }

            if (catalog.Item(itemId) is { OnSummonersRift: false })
            {
                Fail("Cet objet ne se vend pas sur la Faille.");
            }

            // From version 6 an item of one build is worth a slot: it is the only way to play it with the other.
            var allowed = c.Kit.Items.Contains(itemId) && (run.Version < RulesV6 || c.Kit2 is null || c.Kit2.Items.Contains(itemId));
            if (c.ExtraItems.Contains(itemId) || allowed)
            {
                Fail("Cet objet est déjà autorisé.");
            }

            c.ExtraItems[slot] = itemId;
            Log(run, "build", $"{Short(c)} : {catalog.Item(itemId)?.Name ?? $"objet {itemId}"} autorisé en plus", now, champ: c.Uid);
            return new PokelolOutcome();
        }

        /// <summary>
        /// What an egg from these parents could hatch, by the rule the buy applies (a champion not yet in the run
        /// sharing a parent's main position or region), and refused the same way when a parent may not be one. Draws
        /// nothing and changes nothing.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="parentUids">The parents chosen so far: one or two.</param>
        /// <param name="traits">Champion positions and regions; null when unavailable (503).</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>The preview.</returns>
        public static PokelolEggPreviewDto EggPreview(PokelolRunState run, IReadOnlyList<string> parentUids, PokelolTraits? traits, DataDragonCatalog catalog)
        {
            var uids = parentUids.Where(u => !string.IsNullOrWhiteSpace(u)).Distinct().ToList();
            if (uids.Count is 0 or > 2)
            {
                Fail("Choisis un ou deux parents.");
            }

            var parents = uids.Select(uid => EggParentOrFail(run, uid)).ToList();
            var known = traits ?? throw TraitsUnavailable();
            var described = parents.Select(c => EggParentOf(c, "chosen", known)).ToList();
            var (roles, regions, pool) = EggPool(run, described, known, catalog);
            return new PokelolEggPreviewDto
            {
                Parents = described,
                Roles = roles,
                Regions = regions,
                RegionNames = regions.Select(known.RegionName).ToList(),
                Pool = pool,
            };
        }

        /// <summary>
        /// Sets the run aside: it no longer receives games, until it is taken back. Another run of its queue can be
        /// played meanwhile.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome ParkRun(PokelolRunState run, DateTime now)
        {
            if (run.Status is not "starter" and not "active" and not "paused")
            {
                Fail("Seule une run en cours peut être mise de côté.");
            }

            var last = run.Pauses.LastOrDefault();
            if (last is not null && last.To is null)
            {
                last.To = now;
            }

            run.Status = "parked";
            Log(run, "pause", "Run mise de côté : elle ne reçoit plus de games", now);
            return new PokelolOutcome { Toasts = { Toast("info", "Run mise de côté", "Elle ne reçoit plus de games jusqu’à ce que tu la reprennes.") } };
        }

        /// <summary>
        /// Takes a run set aside back: it becomes the active run of its queue again. The games played meanwhile are
        /// not its own.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome ActivateRun(PokelolRunState run, DateTime now)
        {
            if (run.Status != "parked")
            {
                Fail("Cette run n’est pas mise de côté.");
            }

            run.Status = run.StartedOn is null ? "starter" : "active";
            run.ActiveSince = now;
            Log(run, "resume", "Run reprise : les games comptent à nouveau pour elle", now);
            return new PokelolOutcome { Toasts = { Toast("info", "Run reprise", $"C’est ta run {PokelolRuleBook.ModeLabel(run.Mode)} active.") } };
        }

        /// <summary>
        /// Level 2: change the imposed runes (once). From rules version 2 the whole page is imposed, so the whole page
        /// changes, and it must be one League accepts: a new keystone over the old tree's runes could not be played.
        /// Version 1 imposes the keystone alone.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">Champion UID.</param>
        /// <param name="keystone">Keystone rune (version 1).</param>
        /// <param name="page">The new page (version 2 and later).</param>
        /// <param name="catalog">Data Dragon catalog: the rune trees and their rows.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome ChangeKeystone(PokelolRunState run, string uid, int keystone, PokelolRunePage? page, DataDragonCatalog catalog, DateTime now)
        {
            var c = GetChamp(run, uid) ?? Fail<PokelolChampion>("Champion introuvable.");
            NeedLevel(run, c, 2, "Le changement de runes");
            if (c.PerksUsed.Runes)
            {
                Fail("Changement de runes : déjà utilisé (c’est définitif).");
            }

            if (run.Version >= RulesV2)
            {
                if (page is null)
                {
                    Fail("Choisis la page de runes entière : la rune majeure seule ne suffit pas.");
                }

                var problem = PokelolRunePages.Problem(page, catalog.Runes);
                if (problem is not null)
                {
                    Fail(problem);
                }

                c.Kit.Page = PokelolRunePages.Ordered(page!, catalog.Runes);
                c.Kit.Keystone = page!.Keystone;
                c.PerksUsed.Runes = true;
                Log(run, "build", $"{Short(c)} change de page de runes (définitif)", now, champ: c.Uid);
                return new PokelolOutcome();
            }

            if (keystone <= 0)
            {
                Fail("Rune inconnue.");
            }

            c.Kit.Keystone = keystone;
            c.PerksUsed.Runes = true;
            Log(run, "build", $"{Short(c)} change de rune majeure (définitif)", now, champ: c.Uid);
            return new PokelolOutcome();
        }

        /// <summary>
        /// Level 3: a second rune page allowed (once). From rules version 2 the whole page is imposed, so the second
        /// one is a whole page too, one League accepts; version 1 allows a second keystone alone.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">Champion UID.</param>
        /// <param name="keystone">Keystone rune (version 1).</param>
        /// <param name="page">The second page (version 2 and later).</param>
        /// <param name="catalog">Data Dragon catalog: the rune trees and their rows.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome SetExtraKeystone(PokelolRunState run, string uid, int keystone, PokelolRunePage? page, DataDragonCatalog catalog, DateTime now)
        {
            var c = GetChamp(run, uid) ?? Fail<PokelolChampion>("Champion introuvable.");
            NeedLevel(run, c, 3, "La 2e page de runes");
            if (c.ExtraKeystone is not null)
            {
                Fail("2e page de runes déjà choisie (c’est définitif).");
            }

            if (run.Version >= RulesV2)
            {
                if (page is null)
                {
                    Fail("Choisis la 2e page de runes entière : la rune majeure seule ne suffit pas.");
                }

                var problem = PokelolRunePages.Problem(page, catalog.Runes);
                if (problem is not null)
                {
                    Fail(problem);
                }

                // The same page as one already imposed would spend the level for nothing.
                var extra = PokelolRunePages.Ordered(page!, catalog.Runes);
                if (PokelolRunePages.Same(extra, c.Kit.Page) || PokelolRunePages.Same(extra, c.Kit2?.Page))
                {
                    Fail("Cette page de runes est déjà la tienne : choisis-en une autre.");
                }

                c.ExtraPage = extra;
                c.ExtraKeystone = extra.Keystone;
                Log(run, "build", $"{Short(c)} : 2e page de runes autorisée", now, champ: c.Uid);
                return new PokelolOutcome();
            }

            if (keystone <= 0)
            {
                Fail("Rune inconnue.");
            }

            c.ExtraKeystone = keystone;
            Log(run, "build", $"{Short(c)} : 2e rune majeure autorisée", now, champ: c.Uid);
            return new PokelolOutcome();
        }

        /// <summary>
        /// Change the whole build, or a second build (PokelolRuleBook.BuildPerkLevel). Recorded on the next game with the champion.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">Champion UID.</param>
        /// <param name="perk">build or second.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome UseBuildPerk(PokelolRunState run, string uid, string perk, DateTime now)
        {
            var c = GetChamp(run, uid) ?? Fail<PokelolChampion>("Champion introuvable.");
            if (perk == "build")
            {
                NeedLevel(run, c, PokelolRuleBook.BuildPerkLevel(run.Version, second: false), "Le changement de build");
                if (c.PerksUsed.Build)
                {
                    Fail("Changement de build : déjà utilisé (c’est définitif).");
                }

                c.PerksUsed.Build = true;
            }
            else if (perk == "second")
            {
                NeedLevel(run, c, PokelolRuleBook.BuildPerkLevel(run.Version, second: true), "Le 2e build");
                if (c.PerksUsed.Second)
                {
                    Fail("2e build : déjà utilisé (c’est définitif).");
                }

                c.PerksUsed.Second = true;
            }
            else
            {
                Fail("Bonus inconnu.");
            }

            c.PendingRecord = perk;
            var what = perk == "build" ? "nouveau build" : "2e build";
            var source = perk == "build" ? "les objets de cette game, runes inchangées" : "objets et rune de cette game";
            Log(run, "build", $"{Short(c)} : {what} à la prochaine game ({source})", now, champ: c.Uid);
            return new PokelolOutcome
            {
                Toasts =
                {
                    Toast(
                        "info",
                        perk == "build" ? "Changement de build" : "2e build",
                        perk == "build" ? "Ta prochaine game avec lui fixe ses 6 objets. Ses runes et ses objets en plus ne bougent pas." : "Ta prochaine game avec lui fixe ce build : prends-le sur DPM",
                        c.ChampionId),
                },
            };
        }

        /// <summary>
        /// The champion evolves. From rules version 5, the engine draws one of the player's own skins, at level 5 then at the
        /// last level. Before: at level 10 only, it takes the skin chosen and gains a second life, its next death sending it
        /// back to what it was before evolving (skin, build, everything), at level 1.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">Champion UID.</param>
        /// <param name="skin">Skin number chosen, 0 for the base skin (before rules version 5).</param>
        /// <param name="ctx">Engine context, owned skins set.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome Evolve(PokelolRunState run, string uid, int skin, PokelolContext ctx)
        {
            var c = GetChamp(run, uid) ?? Fail<PokelolChampion>("Champion introuvable.");
            if (!IsLive(run))
            {
                Fail("La run est terminée.");
            }

            if (c.Status != "alive")
            {
                Fail("Seul un champion vivant peut évoluer.");
            }

            if (run.Version >= RulesV5)
            {
                return EvolveIntoSkin(run, c, ctx);
            }

            if (c.Level < EvolutionLevel(run, 2))
            {
                Fail($"L’évolution se débloque au niveau {EvolutionLevel(run, 2)}.");
            }

            if (c.PreEvolution is not null)
            {
                Fail($"{Short(c)} a déjà évolué.");
            }

            var meta = ctx.Catalog.ChampionByKey(c.Key);
            string skinName = BaseSkinName;
            if (skin != 0)
            {
                var owned = ctx.OwnedSkins is not null && ctx.OwnedSkins.TryGetValue(c.Key, out var nums) && nums.Contains(skin);
                var known = meta?.Skins.FirstOrDefault(s => s.Num == skin);
                if (!owned || known is null)
                {
                    Fail("Ce skin n’est pas dans ta collection : ouvre l’app JungleDiff et ton client LoL pour la lire.");
                }

                skinName = known!.Name;
            }

            c.PreEvolution = new PokelolEvolution
            {
                SkinNum = c.SkinNum,
                SkinName = c.SkinName,
                Build = c.Build,
                Kit = CopyKit(c.Kit),
                ExtraItems = c.ExtraItems.ToList(),
                GameNo = run.Games.Count,
            };
            c.SkinNum = skin;
            c.SkinName = skinName;
            c.SkinPending = false;
            c.RenameOpen = true;
            Log(run, "evolve", $"{Short(c)} évolue : {skinName}, et une 2e vie", ctx.Now, champ: c.Uid);
            return new PokelolOutcome
            {
                Toasts = { Toast("level", $"{Short(c)} a évolué !", $"{skinName} · 2e vie : sa prochaine mort le ramène au niveau 1, tel qu’il était avant", c.ChampionId) },
            };
        }

        // ───────────────────────── Capture wheel ─────────────────────────

        /// <summary>
        /// Spins a capture wheel (or rerolls one already spun, with a reroll from the shop).
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="wheelId">Wheel ID.</param>
        /// <param name="ctx">Engine context.</param>
        /// <param name="reroll">Whether this is a reroll.</param>
        /// <returns>The wheel.</returns>
        public static PokelolWheel SpinWheel(PokelolRunState run, string wheelId, PokelolContext ctx, bool reroll)
        {
            var w = GetWheel(run, wheelId);
            if (reroll)
            {
                if (w.Status != "spun")
                {
                    Fail("Rien à relancer.");
                }

                if (Count(run.Inventory, "reroll") < 1)
                {
                    Fail("Il te faut une Relance de roue (boutique).");
                }

                run.Inventory["reroll"] = Count(run.Inventory, "reroll") - 1;
                w.Rerolls++;
                Log(run, "item", "Relance de roue utilisée", ctx.Now, w.GameNo);
            }
            else if (w.Status != "ready")
            {
                Fail("Cette roue n’est pas prête.");
            }

            var owned = run.Champions.Select(c => c.Key).ToHashSet();
            var eligible = w.Candidates.Select((c, i) => (c, i)).Where(x => !owned.Contains(x.c.Key)).ToList();
            if (eligible.Count == 0)
            {
                Fail("Aucun champion disponible.");
            }

            var pick = eligible[ctx.Rng.Next(eligible.Count)];
            var meta = ctx.Catalog.ChampionByKey(pick.c.Key);
            var shiny = ShinyRoll(run.Rules, ctx.Rng.NextDouble());
            var skin = NewSkin(run, meta, shiny, ctx);
            w.Winner = pick.i;
            w.Result = new PokelolWheelResult
            {
                SkinNum = skin.Num,
                SkinName = skin.Name,
                SkinPending = skin.Pending,
                Build = meta is not null ? PokelolArchetypes.ChampionBuild(meta, ctx.Rng.NextDouble) : null,
                Shiny = shiny,
            };
            w.Status = "spun";
            w.SpunOn = ctx.Now;
            return w;
        }

        /// <summary>
        /// Confirms a spun wheel: the champion joins the run.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="wheelId">Wheel ID.</param>
        /// <param name="nickname">Nickname given.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome ConfirmWheel(PokelolRunState run, string wheelId, string? nickname, DateTime now)
        {
            var w = GetWheel(run, wheelId);
            if (w.Status != "spun" || w.Winner is null || w.Result is null)
            {
                Fail("La roue n’a pas encore tourné.");
            }

            var cand = w.Candidates[w.Winner!.Value];
            var r = w.Result!;
            var ch = MakeChampion(
                run,
                new PokelolStarterOption
                {
                    ChampionId = cand.Id,
                    Key = cand.Key,
                    Name = cand.Name,
                    Title = cand.Title,
                    SkinNum = r.SkinNum,
                    SkinName = r.SkinName,
                    SkinPending = r.SkinPending,
                    Build = r.Build,
                    Shiny = r.Shiny,
                    Kit = r.Kit,
                },
                "wheel",
                nickname,
                now,
                w.GameNo);
            var dest = Place(run, ch);
            w.Status = "done";
            w.ResultUid = ch.Uid;
            Log(run, "capture", $"Capture de {Display(ch)}{(ch.Shiny ? " ✦ SHINY" : string.Empty)}{(dest == "pc" ? " (au PC)" : string.Empty)}", now, w.GameNo, ch.Uid);
            return new PokelolOutcome
            {
                Toasts = { Toast("capture", $"{(ch.Shiny ? "✦ SHINY ! " : string.Empty)}{Short(ch)} capturé·e !", dest == "team" ? "Rejoint l’équipe" : "Rangé·e au PC", ch.ChampionId, shiny: ch.Shiny) },
            };
        }

        // ───────────────────────── Team / PC ─────────────────────────

        /// <summary>
        /// Gives a champion a nickname.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">Champion UID.</param>
        /// <param name="nickname">Nickname.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome RenameChampion(PokelolRunState run, string uid, string? nickname)
        {
            var c = GetChamp(run, uid) ?? Fail<PokelolChampion>("Champion introuvable.");
            if (!c.RenameOpen)
            {
                Fail("Comme dans Pokémon : un surnom se donne à son arrivée ou à son évolution.");
            }

            // Null: the arrival window was closed without a name; the current nickname stays and the chance passes.
            if (nickname is not null)
            {
                c.Nickname = CleanNickname(nickname);
            }

            c.RenameOpen = false;
            return new PokelolOutcome();
        }

        /// <summary>
        /// Moves a champion: into a team with a free slot is free; out of the team costs a team change.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">Champion UID.</param>
        /// <param name="to">team or pc.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome MoveChampion(PokelolRunState run, string uid, string to, DateTime now)
        {
            var c = GetChamp(run, uid) ?? Fail<PokelolChampion>("Champion introuvable.");
            NotAway(c);
            if (c.Status != "alive")
            {
                Fail("Ce champion n’est plus là.");
            }

            if (to == "team")
            {
                if (run.Team.Contains(uid))
                {
                    return new PokelolOutcome();
                }

                if (TeamChamps(run).Count >= TeamSize(run))
                {
                    Fail($"L’équipe est pleine ({TeamSize(run)} places) : envoie d’abord quelqu’un au PC.");
                }

                run.Pc.Remove(uid);
                run.Team.Add(uid);
                Log(run, "move", $"{Short(c)} rejoint l’équipe", now, champ: uid);
            }
            else
            {
                if (run.Pc.Contains(uid))
                {
                    return new PokelolOutcome();
                }

                if (run.Version >= RulesV2 && TeamChamps(run).Count(x => x.Status == "alive") <= 1)
                {
                    Fail("Garde au moins un champion dans l’équipe : si elle tombe en entier, la run est perdue.");
                }

                if (run.TeamChanges < 1)
                {
                    Fail(NoTeamChange(run));
                }

                run.TeamChanges--;
                run.Team.Remove(uid);
                run.Pc.Add(uid);
                Log(run, "move", $"{Short(c)} part au PC (changement d’équipe utilisé, {run.TeamChanges} restant{(run.TeamChanges > 1 ? "s" : string.Empty)})", now, champ: uid);
            }

            return new PokelolOutcome();
        }

        /// <summary>
        /// Puts the team or the PC in the player's order (dragged on the run page): free, it changes nothing but the order
        /// the champions are shown in. The order must hold the same champions as the list it reorders.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="to">team or pc.</param>
        /// <param name="order">The champions' UIDs, in their new order.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome OrderChampions(PokelolRunState run, string to, IReadOnlyList<string> order)
        {
            var list = to switch
            {
                "team" => run.Team,
                "pc" => run.Pc,
                _ => Fail<List<string>>("Choisis l’équipe ou le PC."),
            };

            if (order.Count != list.Count || order.Distinct().Count() != order.Count || !order.All(list.Contains))
            {
                Fail(to == "team" ? "L’équipe a changé entre-temps : recharge la page." : "Le PC a changé entre-temps : recharge la page.");
            }

            list.Clear();
            list.AddRange(order);
            return new PokelolOutcome();
        }

        /// <summary>
        /// Puts the items of a build in the player's order (dragged on the run page): free, it changes nothing but the order they
        /// are shown in. The order must hold the same items; an extra slot still free stays where it is.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">Champion UID.</param>
        /// <param name="to">kit, kit2 or extra.</param>
        /// <param name="order">The items, in their new order.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome OrderItems(PokelolRunState run, string uid, string to, IReadOnlyList<int> order)
        {
            var c = GetChamp(run, uid) ?? Fail<PokelolChampion>("Champion introuvable.");
            var list = to switch
            {
                "kit" => c.Kit.Items,
                "kit2" => c.Kit2?.Items,
                "extra" => c.ExtraItems,
                _ => null,
            } ?? Fail<List<int>>("Choisis un build de ce champion.");

            if (!order.OrderBy(id => id).SequenceEqual(list.Where(id => id > 0).OrderBy(id => id)))
            {
                Fail("Ce build a changé entre-temps : recharge la page.");
            }

            var next = 0;
            for (var i = 0; i < list.Count; i++)
            {
                list[i] = list[i] > 0 ? order[next++] : list[i];
            }

            return new PokelolOutcome();
        }

        /// <summary>
        /// Edits the team: a PC champion takes a team champion's place (one team change).
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="outUid">Team champion leaving.</param>
        /// <param name="inUid">PC champion joining.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome SwapChampions(PokelolRunState run, string outUid, string inUid, DateTime now)
        {
            var leaving = GetChamp(run, outUid) ?? Fail<PokelolChampion>("Champion introuvable.");
            var joining = GetChamp(run, inUid) ?? Fail<PokelolChampion>("Champion introuvable.");
            NotAway(leaving);
            if (!run.Team.Contains(leaving.Uid))
            {
                Fail($"{Short(leaving)} n’est pas dans l’équipe.");
            }

            if (!run.Pc.Contains(joining.Uid) || joining.Status != "alive")
            {
                Fail($"{Short(joining)} n’est pas au PC.");
            }

            if (run.TeamChanges < 1)
            {
                Fail(NoTeamChange(run));
            }

            run.TeamChanges--;
            run.Team[run.Team.IndexOf(leaving.Uid)] = joining.Uid;
            run.Pc.Remove(joining.Uid);
            run.Pc.Add(leaving.Uid);
            Log(run, "move", $"Changement d’équipe : {Short(joining)} remplace {Short(leaving)} ({run.TeamChanges} restant{(run.TeamChanges > 1 ? "s" : string.Empty)})", now, champ: joining.Uid);
            return new PokelolOutcome
            {
                Toasts = { Toast("info", "Équipe modifiée", $"{Short(joining)} remplace {Short(leaving)}", joining.ChampionId) },
            };
        }

        /// <summary>
        /// How many more valid games a run waits before trading with another player again: 0 when it may.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>The games left.</returns>
        public static int TradeWait(PokelolRunState run)
            => run.LastTradeGame is int last ? Math.Max(0, last + run.Rules.TradeEvery - run.ValidGames) : 0;

        /// <summary>
        /// Why two runs cannot trade, in French, or null when they can: two runs in progress of one queue, each giving
        /// a living champion of its team or PC that parents no egg in incubation and the gold it has, receiving no champion it
        /// has ever had (alive, dead, gone or traded away), and having waited `TradeEvery` valid games since its last trade. The caller tells
        /// the players apart (two different people) and names them.
        /// </summary>
        /// <param name="from">The run offering.</param>
        /// <param name="fromWho">The name of the player offering.</param>
        /// <param name="fromUid">The champion offered.</param>
        /// <param name="fromGold">The gold offered.</param>
        /// <param name="to">The run asked.</param>
        /// <param name="toWho">The name of the player asked.</param>
        /// <param name="toUid">The champion asked.</param>
        /// <param name="toGold">The gold asked.</param>
        /// <returns>The reason, or null.</returns>
        public static string? TradeProblem(PokelolRunState from, string fromWho, string fromUid, int fromGold, PokelolRunState to, string toWho, string toUid, int toGold)
        {
            if (from.Id == to.Id)
            {
                return "Choisis la run d’un autre joueur.";
            }

            if (from.Mode != to.Mode)
            {
                return "On n’échange qu’entre runs de la même file.";
            }

            if (!IsLive(from) || !IsLive(to))
            {
                return "Les deux runs doivent être en cours.";
            }

            return TradeSideProblem(from, fromWho, fromUid, fromGold, to, toUid) ?? TradeSideProblem(to, toWho, toUid, toGold, from, fromUid);
        }

        /// <summary>
        /// Trades two champions and gold between two runs (checked by <see cref="TradeProblem"/> first). A champion
        /// arrives as it was — level, builds, runes, shiny, nickname, stats, its skin when the receiving player owns it —
        /// but with a new champion's affinity and no rest, sadness or neglect, and takes the place of the one given,
        /// team or PC, which stays in its run as traded. Each run then waits `TradeEvery` valid games before its next trade.
        /// </summary>
        /// <param name="from">The run offering.</param>
        /// <param name="fromWho">The name of the player offering.</param>
        /// <param name="fromUid">The champion offered.</param>
        /// <param name="fromGold">The gold offered.</param>
        /// <param name="fromSkins">The skins the player offering owns, null when unknown.</param>
        /// <param name="to">The run accepting.</param>
        /// <param name="toWho">The name of the player accepting.</param>
        /// <param name="toUid">The champion asked.</param>
        /// <param name="toGold">The gold asked.</param>
        /// <param name="toSkins">The skins the player accepting owns, null when unknown.</param>
        /// <param name="now">Current time.</param>
        /// <returns>Each run's notifications.</returns>
        public static (PokelolOutcome From, PokelolOutcome To) ApplyTrade(PokelolRunState from, string fromWho, string fromUid, int fromGold, Dictionary<string, List<int>>? fromSkins, PokelolRunState to, string toWho, string toUid, int toGold, Dictionary<string, List<int>>? toSkins, DateTime now)
        {
            var problem = TradeProblem(from, fromWho, fromUid, fromGold, to, toWho, toUid, toGold);
            if (problem is not null)
            {
                Fail(problem);
            }

            var given = GetChamp(from, fromUid)!;
            var taken = GetChamp(to, toUid)!;

            // Both copies are taken before either run changes: the champion given stays in its run, marked traded.
            var givenCopy = CopyChampion(given);
            var takenCopy = CopyChampion(taken);
            from.Gold += toGold - fromGold;
            to.Gold += fromGold - toGold;
            return (
                ReceiveTraded(from, toWho, given, takenCopy, toGold - fromGold, fromSkins, now),
                ReceiveTraded(to, fromWho, taken, givenCopy, fromGold - toGold, toSkins, now));
        }

        // ───────────────────────── Shop ─────────────────────────

        /// <summary>
        /// Buys a shop item.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="itemId">Shop item ID.</param>
        /// <param name="parents">The parents chosen for an egg, by champion UID.</param>
        /// <param name="ctx">Engine context.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome BuyItem(PokelolRunState run, string itemId, IReadOnlyList<string>? parents, PokelolContext ctx)
        {
            if (!run.Rules.ShopEnabled)
            {
                Fail("La boutique est désactivée pour cette run.");
            }

            if (!IsLive(run))
            {
                Fail("La run n’est pas en cours.");
            }

            var item = PokelolRuleBook.ShopItems.FirstOrDefault(i => i.Id == itemId) ?? Fail<PokelolShopItem>("Objet inconnu.");
            if (item.MinVersion > run.Version)
            {
                Fail("Cet objet n’existe pas dans les règles de cette run.");
            }

            var price = PokelolRuleBook.PriceOf(run.Rules, item);

            // An egg won through a win streak waits in the bag as a coupon: it is spent before any gold.
            var coupon = item.Egg is not null && Count(run.Inventory, itemId) > 0;
            if (!coupon && run.Gold < price)
            {
                Fail("Pas assez d’or.");
            }

            var now = ctx.Now;
            if (item.Egg is not null)
            {
                if (run.Eggs.Count(e => e.Status == "incubating") >= run.Rules.MaxEggs)
                {
                    Fail($"{run.Rules.MaxEggs} œufs au maximum en même temps.");
                }

                var egg = NewEgg(run, item, parents, ctx, null);
                if (coupon)
                {
                    run.Inventory[itemId]--;
                    if (run.Inventory[itemId] <= 0)
                    {
                        run.Inventory.Remove(itemId);
                    }
                }
                else
                {
                    run.Gold -= price;
                }

                var names = string.Join(" × ", egg.Parents.Select(x => x.Name));
                return new PokelolOutcome { Toasts = { Toast("info", $"{egg.Name} : {names}", string.Join(" · ", egg.Goals.Select(g => g.Label))) } };
            }

            run.Gold -= price;
            if (item.Id == "teamTicket")
            {
                GiveTeamChanges(run, 1, now);
                Log(run, "item", $"Ticket d’équipe : +1 changement d’équipe ({run.TeamChanges})", now);
                var plural = run.TeamChanges > 1 ? "s" : string.Empty;
                return new PokelolOutcome { Toasts = { Toast("info", "Ticket d’équipe", $"{run.TeamChanges} changement{plural} disponible{plural}") } };
            }

            run.Inventory[itemId] = Count(run.Inventory, itemId) + 1;
            Log(run, "item", $"Achat : {item.Name} ({price} or)", now);
            return new PokelolOutcome { Toasts = { Toast("info", "Achat", $"{item.Name} ajouté à l’inventaire") } };
        }

        /// <summary>
        /// Uses an item from the inventory.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="itemId">Shop item ID.</param>
        /// <param name="target">Champion UID it is used on.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome UseItem(PokelolRunState run, string itemId, string? target, DateTime now)
        {
            if (Count(run.Inventory, itemId) < 1)
            {
                Fail("Tu n’as pas cet objet.");
            }

            if (!IsLive(run) && itemId != "revive")
            {
                Fail("La run n’est pas en cours.");
            }

            var c = target is not null ? GetChamp(run, target) : null;
            var outcome = new PokelolOutcome();
            switch (itemId)
            {
                case "revive":
                    if (c is null || c.Status != "dead")
                    {
                        Fail("Choisis un champion mort au combat.");
                    }

                    c!.Status = "alive";
                    c.DiedOn = null;
                    c.DeathCause = null;
                    c.Epitaph = null;
                    c.Flowers.Clear();
                    c.AvengedGame = null;
                    c.Idle = 0;
                    c.Sad = false;
                    c.RestLeft = 0;
                    c.Affinity = run.Rules.AffinityStart;
                    c.Hp = run.Version >= RulesV6 ? Math.Max(1, MaxHp(run, c) / 2) : null;
                    c.Ailment = null;
                    c.Revived++;

                    // A team that fell entirely takes it back at once: the PC does not count.
                    var where = run.Team.Count == 0 ? "dans l’équipe" : "au PC";
                    (run.Team.Count == 0 ? run.Team : run.Pc).Add(c.Uid);
                    Log(run, "revive", $"{Short(c)} revient d’entre les morts ({where})", now, champ: c.Uid);
                    outcome.Toasts.Add(Toast("capture", "Rappel", $"{Short(c)} est de retour, {where}", c.ChampionId));
                    if (run.Status == "over" && !run.Won)
                    {
                        run.Status = "active";
                        run.EndedOn = null;
                    }

                    break;

                case "potion" or "fullRestore" or "antidote" or "burnHeal" or "iceHeal":
                    Heal(run, itemId, c, now, outcome);
                    break;

                case "candy":
                    if (c is null || c.Status != "alive")
                    {
                        Fail("Choisis un champion vivant.");
                    }

                    if (c!.Level >= run.Rules.MaxLevel)
                    {
                        Fail($"{Short(c)} est déjà au niveau maximum.");
                    }

                    var unlocked = GainLevels(run, c, 1, now, null);
                    outcome.Toasts.Add(Toast("level", $"{Short(c)} niveau {c.Level}", unlocked.Count > 0 ? string.Join(" · ", unlocked) : "Super Bonbon", c.ChampionId));
                    break;

                case "treat":
                    if (c is null || c.Status != "alive")
                    {
                        Fail("Choisis un champion vivant.");
                    }

                    if (!run.Team.Contains(c!.Uid))
                    {
                        Fail("La friandise se donne à un champion de l’équipe : au PC, l’affinité ne bouge pas.");
                    }

                    if (PokelolRuleBook.IsResting(c))
                    {
                        Fail($"{Short(c)} se repose : c’est la Potion de calme qui le remet sur pied.");
                    }

                    c.Idle = 0;
                    c.Sad = false;
                    c.Affinity = 2;
                    Log(run, "item", $"Friandise donnée à {Short(c)} : affinité à 2, oubli remis à zéro", now, champ: c.Uid);
                    break;

                case "bond":
                    {
                        if (c is null || c.Status != "alive")
                        {
                            Fail("Choisis un champion vivant.");
                        }

                        if (PokelolRuleBook.IsPrivileged(run, c!.Shiny))
                        {
                            Fail("L’affinité ne compte pas pour un shiny.");
                        }

                        if (!run.Team.Contains(c.Uid))
                        {
                            Fail("Le lien se noue avec un champion de l’équipe.");
                        }

                        var limit = PokelolRuleBook.ObedienceLimitOf(run.Rules, c);
                        var before = c.Affinity;
                        c.Affinity = limit > 0 ? Math.Min(limit - 1, before + 3) : before + 3;
                        if (c.Affinity <= before)
                        {
                            c.Affinity = before;
                            Fail($"{Short(c)} est déjà au plus haut sans avoir besoin de repos.");
                        }

                        c.Idle = 0;
                        c.Sad = false;
                        Log(run, "item", $"Lien d’amitié avec {Short(c)} : affinité {before} → {c.Affinity}", now, champ: c.Uid);
                        break;
                    }

                case "obey":
                    if (c is null || c.Status != "alive")
                    {
                        Fail("Choisis un champion vivant.");
                    }

                    if (!PokelolRuleBook.IsResting(c))
                    {
                        Fail($"{Short(c!)} ne se repose pas.");
                    }

                    c!.RestLeft = 0;
                    c.Affinity = Math.Max(0, PokelolRuleBook.ObedienceLimitOf(run.Rules, c) - 2);
                    Log(run, "item", $"Potion de calme pour {Short(c)} : fin du repos, il peut rejouer (affinité {c.Affinity})", now, champ: c.Uid);
                    break;

                case "drink":
                    if (c is null || !run.Team.Contains(c.Uid) || !PokelolRuleBook.IsResting(c))
                    {
                        Fail("Choisis un champion de l’équipe au repos.");
                    }

                    c!.RestLeft = 0;
                    c.Affinity = Math.Max(0, PokelolRuleBook.ObedienceLimitOf(run.Rules, c) - 1);
                    Log(run, "item", $"Boisson fraîche pour {Short(c)} : un cran de fatigue en moins, il peut rejouer (affinité {c.Affinity})", now, champ: c.Uid);
                    break;

                case "berry":
                    if (c is null || c.Status != "alive" || !run.Team.Contains(c.Uid) || c.Idle <= 0)
                    {
                        Fail("Choisis un champion négligé de l’équipe.");
                    }

                    c!.Idle--;
                    c.Sad = run.Rules.NeglectAfter > 0 && c.Idle >= run.Rules.NeglectAfter;
                    Log(run, "item", $"Baie du souvenir pour {Short(c)} : négligence à {c.Idle}{(c.Sad ? string.Empty : ", il n’est pas triste")}", now, champ: c.Uid);
                    break;

                case "pcKey":
                    GiveTeamChanges(run, 1, now);
                    Log(run, "item", $"Clé du PC : +1 changement d’équipe ({run.TeamChanges})", now);
                    outcome.Toasts.Add(Toast("info", "Le PC est ouvert", "+1 changement d’équipe"));
                    break;

                case "ball":
                    if (run.BallArmed)
                    {
                        Fail("Une Poké Ball est déjà prête à être lancée.");
                    }

                    run.BallArmed = true;
                    Log(run, "item", "Poké Ball prête : le prochain premier kill sur un champion que tu n’as pas le capture", now);
                    outcome.Toasts.Add(Toast("capture", "Poké Ball prête", "Ton premier kill sur un champion que tu n’as pas le capture à coup sûr"));
                    break;

                case "lure":
                    OpenRound(run, null, outcome.Toasts, now, "Parfum de capture : la prochaine game est une game de capture");
                    PlanNextEvent(run);
                    break;

                default:
                    Fail("Cet objet s’utilise tout seul.");
                    break;
            }

            run.Inventory[itemId] = Count(run.Inventory, itemId) - 1;
            return outcome;
        }

        // ───────────────────────── Run: pause, rules ─────────────────────────

        /// <summary>
        /// Pauses the run: games no longer count, the rank is still followed.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome PauseRun(PokelolRunState run, DateTime now)
        {
            if (run.Status != "active")
            {
                Fail("La run n’est pas en cours.");
            }

            run.Status = "paused";
            run.Pauses.Add(new PokelolPause { From = now });
            Log(run, "pause", "Run mise en pause : les games ne comptent pas", now);
            return new PokelolOutcome();
        }

        /// <summary>
        /// Resumes a paused run.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome ResumeRun(PokelolRunState run, DateTime now)
        {
            if (run.Status != "paused")
            {
                Fail("La run n’est pas en pause.");
            }

            run.Status = "active";
            var last = run.Pauses.LastOrDefault();
            if (last is not null && last.To is null)
            {
                last.To = now;
            }

            Log(run, "resume", "Reprise de la run", now);
            return new PokelolOutcome();
        }

        /// <summary>
        /// Archives a run.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome AbandonRun(PokelolRunState run, DateTime now)
        {
            if (run.Status is "over" or "abandoned")
            {
                return new PokelolOutcome();
            }

            run.Status = "abandoned";
            run.EndedOn = now;
            Log(run, "run_over", "Run archivée", now);
            return new PokelolOutcome();
        }

        /// <summary>
        /// Replaces the rules of a run.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="rules">New rules.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome UpdateRules(PokelolRunState run, PokelolRules rules, DateTime now)
        {
            run.Rules = PokelolRuleBook.Sanitize(rules, run.Mode);
            Log(run, "info", "Règles de la run modifiées", now);
            return new PokelolOutcome();
        }

        // ───────────────────────── Private ─────────────────────────
        private static string? TradeSideProblem(PokelolRunState run, string who, string uid, int gold, PokelolRunState other, string otherUid)
        {
            var c = GetChamp(run, uid);
            if (c is null || c.Status != "alive" || !(run.Team.Contains(uid) || run.Pc.Contains(uid)))
            {
                return $"{who} n’a plus ce champion.";
            }

            if (run.Eggs.Any(e => e.Status == "incubating" && e.Parents.Any(p => p.Uid == uid)))
            {
                return $"{Short(c)} est parent d’un œuf en couveuse chez {who} : il reste jusqu’à l’éclosion.";
            }

            if (gold < 0)
            {
                return "L’or échangé ne peut pas être négatif.";
            }

            if (gold > run.Gold)
            {
                return $"{who} n’a que {run.Gold} or, pas {gold}.";
            }

            var wait = TradeWait(run);
            if (wait > 0)
            {
                return $"{who} pourra échanger dans {wait} game{(wait > 1 ? "s" : string.Empty)}.";
            }

            // A champion once in the run never comes back, as for the wheels, drops and eggs: dead, gone or traded away.
            var incoming = GetChamp(other, otherUid);
            var held = incoming is null ? null : run.Champions.FirstOrDefault(x => x.Uid != uid && x.Key == incoming.Key);
            return held switch
            {
                null => null,
                { Status: "alive" } => $"{who} a déjà {incoming!.Name}.",
                _ => $"{who} a déjà eu {incoming!.Name} dans sa run : il ne revient pas.",
            };
        }

        private static PokelolChampion CopyChampion(PokelolChampion c)
            => System.Text.Json.JsonSerializer.Deserialize<PokelolChampion>(System.Text.Json.JsonSerializer.Serialize(c))!;

        // The champion received by a trade (a copy) under a new UID, in the place of the one given, which stays in the
        // run as traded: the run's history, summary and journal keep it.
        private static PokelolOutcome ReceiveTraded(PokelolRunState run, string partner, PokelolChampion given, PokelolChampion ch, int gold, Dictionary<string, List<int>>? skins, DateTime now)
        {
            ch.Uid = $"c{++run.Seq}";
            ch.Affinity = StartAffinity(run, ch.Shiny);
            ch.Ailment = run.Version >= RulesV6 ? ch.Ailment : null;
            ch.HalfLevel = ch.HalfLevel && run.Version >= RulesV6;
            ch.Idle = 0;
            ch.PcIdle = 0;
            ch.Sad = false;
            ch.RestLeft = 0;
            ch.HalfDecay = false;
            ch.Whim = null;
            ch.WhimKit = null;
            ch.RenameOpen = false;
            ch.History = new List<int>();
            ch.EggCooldownUntil = 0;
            ch.ObtainedOn = now;
            ch.ObtainedHow = "trade";
            ch.ObtainedGame = run.ValidGames;

            // What it held stays with the player who gave it.
            ch.Held = null;
            DropHeld(run, given);

            // Version 5 has no second life: an evolution from an older run counts as the first of the two, its skin earned.
            if (run.Version >= RulesV5 && ch.PreEvolution is not null)
            {
                ch.PreEvolution = null;
                if (!ch.Shiny)
                {
                    ch.EvolutionStage = Math.Max(ch.EvolutionStage, 1);
                    if (ch.SkinNum != 0 && ch.EvolvedSkins.All(s => s.Num != ch.SkinNum))
                    {
                        ch.EvolvedSkins.Add(new PokelolSkinDto { Num = ch.SkinNum, Name = ch.SkinName });
                    }
                }
            }

            ch.Hp = run.Version >= RulesV6 ? Math.Min(ch.Hp ?? int.MaxValue, MaxHp(run, ch)) : null;

            // Only the skins its new owner has too: those it earned by evolving, then the one it wears.
            var owned = skins?.GetValueOrDefault(ch.Key);
            ch.EvolvedSkins.RemoveAll(s => owned?.Contains(s.Num) != true);
            if (ch.SkinNum != 0 && !(ch.Shiny && run.Version >= RulesV5) && owned?.Contains(ch.SkinNum) != true)
            {
                ch.SkinNum = 0;
                ch.SkinName = BaseSkinName;
            }

            ch.SkinPending = false;

            var place = run.Team.IndexOf(given.Uid);
            var list = place >= 0 ? run.Team : run.Pc;
            list[place >= 0 ? place : run.Pc.IndexOf(given.Uid)] = ch.Uid;
            given.Status = "traded";
            given.TradedOn = now;
            given.TradedWith = partner;
            given.RestLeft = 0;
            given.Sad = false;
            given.RenameOpen = false;
            given.SkinPending = false;
            run.Champions.Add(ch);
            run.LastTradeGame = run.ValidGames;

            var coins = gold > 0 ? $", avec {gold} or en plus" : gold < 0 ? $", contre {-gold} or" : string.Empty;
            Log(run, "trade", $"Échange avec {partner} : {Short(given)} part, {Short(ch)} arrive{coins}", now, null, ch.Uid);
            var outcome = new PokelolOutcome();
            outcome.Toasts.Add(Toast("capture", $"{Short(ch)} arrive par échange", $"Contre {Short(given)}, avec {partner}{coins}", ch.ChampionId, ch.Uid, ch.Shiny));
            return outcome;
        }

        private static string Short(PokelolChampion c) => string.IsNullOrEmpty(c.Nickname) ? c.Name : c.Nickname;

        private static string CleanNickname(string? nickname)
        {
            var n = (nickname ?? string.Empty).Trim();
            return n.Length > 24 ? n[..24] : n;
        }

        private static int Count(Dictionary<string, int> inventory, string id) => inventory.TryGetValue(id, out var n) ? n : 0;

        private static int StartAffinity(PokelolRunState run, bool shiny) => PokelolRuleBook.IsPrivileged(run, shiny) ? run.Rules.AffinityShiny : run.Rules.AffinityStart;

        private static bool ShinyRoll(PokelolRules rules, double r) => rules.ShinyOdds > 0 && r < 1.0 / rules.ShinyOdds;

        private static void Fail(string message) => throw new PokelolEngineException(message);

        private static T Fail<T>(string message) => throw new PokelolEngineException(message);

        private static void NotPrivileged(PokelolRunState run, PokelolChampion c)
        {
            if (PokelolRuleBook.IsPrivileged(run, c.Shiny))
            {
                Fail("Un shiny joue déjà ce qu’il veut.");
            }
        }

        private static void NeedLevel(PokelolRunState run, PokelolChampion c, int level, string what)
        {
            NotPrivileged(run, c);

            if (c.Level < level)
            {
                Fail($"{what} se débloque au niveau {level}.");
            }
        }

        private static PokelolToast Toast(string kind, string title, string text, string? icon = null, string? uid = null, bool shiny = false)
            => new PokelolToast { Kind = kind, Title = title, Text = text, Icon = icon, Uid = uid, Shiny = shiny };

        private static PokelolKit Recorded(PokelolKit kit) => new PokelolKit
        {
            Items = kit.Items.Take(6).ToList(),
            Keystone = kit.Keystone,
            Page = kit.Page,
            From = kit.From,
            Role = kit.Role,
            Victim = kit.Victim,
            Game = kit.Game,
            Recorded = true,
        };

        // Fills a champion's experience bar by halves: two make a level, one left over stays in the bar.
        private static List<string> Learn(PokelolRunState run, PokelolChampion c, int halves, DateTime now, int? gameNo)
        {
            var total = halves + (c.HalfLevel ? 1 : 0);
            c.HalfLevel = total % 2 == 1;
            if (total >= 2)
            {
                return GainLevels(run, c, total / 2, now, gameNo);
            }

            Log(run, "level", $"{Short(c)} gagne la moitié d’un niveau : sa barre d’expérience est à 50 %", now, gameNo, c.Uid);
            return new List<string>();
        }

        /// <summary>
        /// Raises a champion's level, up to the maximum, with the gifts and the journal lines of each level reached.
        /// </summary>
        /// <returns>What the levels unlock, in words.</returns>
        private static List<string> GainLevels(PokelolRunState run, PokelolChampion c, int gain, DateTime now, int? gameNo)
        {
            var perks = new List<string>();
            var from = c.Level;
            c.Level = Math.Min(run.Rules.MaxLevel, from + gain);
            c.HalfLevel = c.HalfLevel && c.Level < run.Rules.MaxLevel;
            for (var lv = from + 1; lv <= c.Level; lv++)
            {
                PokelolRuleBook.LevelPerksOf(run.Version).TryGetValue(lv, out var perk);
                if (perk is not null)
                {
                    perks.Add($"niv. {lv} : {perk}");
                }

                if (PokelolRuleBook.LevelGift(run.Version, lv) is { } gift)
                {
                    run.Inventory[gift.Id] = Count(run.Inventory, gift.Id) + 1;
                }

                Log(run, "level", $"{Short(c)} passe niveau {lv}{(perk is not null ? $" : {perk}" : string.Empty)}", now, gameNo, c.Uid);
            }

            return perks;
        }

        private static void Log(PokelolRunState run, string type, string text, DateTime now, int? gameNo = null, string? champ = null, bool? win = null, string? tier = null)
        {
            run.Journal.Add(new PokelolJournalEntry
            {
                Id = ++run.EventSeq,
                On = now,
                Type = type,
                Text = text,
                GameNo = gameNo,
                Champ = champ,
                Win = win,
                Tier = tier,
            });
        }

        private static List<PokelolStarterOption> DrawStarters(PokelolContext ctx, int n, PokelolRules rules)
        {
            var pool = ctx.Catalog.Champions.ToList();
            var result = new List<PokelolStarterOption>();
            while (result.Count < n && pool.Count > 0)
            {
                var i = ctx.Rng.Next(pool.Count);
                var c = pool[i];
                pool.RemoveAt(i);
                var build = PokelolArchetypes.ChampionBuild(c, ctx.Rng.NextDouble);
                var shiny = ShinyRoll(rules, ctx.Rng.NextDouble());
                var skin = ArrivalSkin(c, shiny, ctx);
                result.Add(new PokelolStarterOption
                {
                    ChampionId = c.Id,
                    Key = c.Key,
                    Name = c.Name,
                    Title = c.Title,
                    SkinNum = skin.Num,
                    SkinName = skin.Name,
                    Build = build,
                    Shiny = shiny,
                });
            }

            return result;
        }

        private static PokelolChampion MakeChampion(PokelolRunState run, PokelolStarterOption src, string how, string? nickname, DateTime now, int gameNo)
        {
            var shiny = src.Shiny;
            var ch = new PokelolChampion
            {
                Uid = $"c{++run.Seq}",
                ChampionId = src.ChampionId,
                Key = src.Key,
                Name = src.Name,
                Title = src.Title,
                SkinNum = src.SkinNum,
                SkinName = string.IsNullOrEmpty(src.SkinName) ? BaseSkinName : src.SkinName,
                SkinPending = src.SkinPending,
                Shiny = shiny,
                Build = src.Build,

                // Imposed build: the base build read online, or the one of the player killed; otherwise the
                // first game with the champion that respects the archetype fixes it.
                // Always a build fixed on arrival: failing a known one, the archetype, whose items fill in as it plays.
                Kit = src.Kit is not null && (src.Kit.Recorded || src.Kit.Items.Count > 0 || run.Version >= RulesV6) ? Recorded(src.Kit) : new PokelolKit { From = "archetype", Recorded = true },
                Nickname = CleanNickname(nickname),

                // The starter and the wheel are named when chosen; a drop or an egg, in its arrival window.
                RenameOpen = how is "kill" or "egg" && string.IsNullOrWhiteSpace(nickname),
                Affinity = StartAffinity(run, shiny),
                Hp = run.Version >= RulesV6 ? run.Rules.ChampionHp : null,
                ObtainedOn = now,
                ObtainedHow = how,
                ObtainedGame = gameNo,
            };
            run.Champions.Add(ch);
            if (shiny)
            {
                Log(run, "shiny", $"✦ {ch.Name} SHINY ! {(PokelolRuleBook.IsPrivileged(run, shiny) ? "Tous les builds, et l’affinité ne compte pas pour lui" : "Plus de captures sur ses kills, et le skin que tu veux")}", now, gameNo, ch.Uid);
            }

            return ch;
        }

        /// <summary>
        /// A new champion goes into the team if there is room, to the PC otherwise: the player does not choose.
        /// </summary>
        private static string Place(PokelolRunState run, PokelolChampion ch)
        {
            if (TeamChamps(run).Count < TeamSize(run))
            {
                run.Team.Add(ch.Uid);
                return "team";
            }

            run.Pc.Add(ch.Uid);
            return "pc";
        }

        private static void OpenRound(PokelolRunState run, PokelolGameRecord? rec, List<PokelolToast> toasts, DateTime now, string? text)
        {
            run.Rounds.Pending++;
            run.Rounds.Opened++;
            Log(run, "round_open", text ?? "Round de capture ouvert : la prochaine game est une game de capture", now, rec?.No);
            toasts.Add(Toast("round", "Round de capture ouvert", "La prochaine game est une game de capture"));
        }

        private static void GrantBadges(PokelolRunState run, PokelolRank rank, DateTime now, bool initial, int? gameNo, List<PokelolToast>? toasts)
        {
            var idx = PokelolRanks.TierIndex(rank.Tier);
            for (var i = 0; i <= idx; i++)
            {
                var tier = PokelolRanks.Tiers[i];
                if (run.Badges.ContainsKey(tier))
                {
                    continue;
                }

                run.Badges[tier] = new PokelolBadge { On = now, GameNo = gameNo, Initial = initial };
                if (!initial)
                {
                    Log(run, "badge", $"Badge {PokelolRanks.TierFr[tier]} obtenu", now, gameNo, tier: tier);
                    toasts?.Add(Toast("badge", $"Badge {PokelolRanks.TierFr[tier]}", "Nouveau palier atteint sur la montagne"));
                }
            }
        }

        private static void Bury(PokelolRunState run, PokelolChampion c, string cause, int gameNo, PokelolChampionRef? against, string? kda, DateTime now)
        {
            c.Status = cause is "defeat" or "hp" ? "dead" : "gone";
            c.DiedOn = now;
            c.DeathGame = gameNo;
            c.DeathCause = cause;
            c.DeathAgainst = against;
            c.DeathKda = kda;
            c.Epitaph = PokelolEpitaphs.Write(run, c);

            // What it held is lost with it; one that left gave it back.
            if (c.Status == "gone")
            {
                DropHeld(run, c);
            }

            c.Held = null;
            run.Team.Remove(c.Uid);
            run.Pc.Remove(c.Uid);
            OrphanEggGoals(run, c, now);
        }

        // Before version 6, a parent that falls cannot be played any more: its goals move to its position, so the egg stays
        // hatchable. A duo goal keeps the other parent. From version 6 its game is lost (`ParentGames`).
        private static void OrphanEggGoals(PokelolRunState run, PokelolChampion c, DateTime now)
        {
            foreach (var egg in run.Eggs.Where(e => run.Version < RulesV6 && e.Status == "incubating"))
            {
                var parent = egg.Parents.FirstOrDefault(x => x.Uid == c.Uid);
                if (parent is null)
                {
                    continue;
                }

                foreach (var goal in egg.Goals.Where(g => !g.Done))
                {
                    if (goal.Type == "duo" && goal.Keys.Contains(c.Key))
                    {
                        var other = egg.Parents.FirstOrDefault(x => x.Uid != c.Uid);
                        if (other is null || goal.Seen.Contains(other.Key))
                        {
                            goal.Done = true;
                            goal.Progress = goal.Target;
                        }
                        else
                        {
                            goal.Type = "parent_win";
                            goal.ParentUid = other.Uid;
                            goal.Keys = new List<string> { other.Key };
                            goal.Subject = other.Name;
                            goal.Target = 1;
                            goal.Progress = 0;
                            goal.Seen.Clear();
                        }
                    }
                    else if (goal.ParentUid == c.Uid)
                    {
                        var position = PokelolRuleBook.RiotPosition(parent.Role);
                        goal.ParentUid = null;
                        goal.Keys.Clear();
                        goal.N = null;
                        goal.Target = 1;
                        goal.Progress = 0;
                        if (position is not null)
                        {
                            goal.Type = "role_win";
                            goal.Position = position;
                            goal.Subject = PokelolRuleBook.PositionLabel(parent.Role!);
                        }
                        else
                        {
                            goal.Type = "wins";
                            goal.N = 1;
                            goal.Subject = null;
                        }
                    }
                    else
                    {
                        continue;
                    }

                    goal.Label = PokelolRuleBook.EggGoalLabel(goal);
                    Log(run, "egg", $"{egg.Name} : {Short(c)} n’est plus là, le défi devient « {goal.Label} »", now, champ: c.Uid);
                }

                // An egg whose last goal just fell done hatches on the next game that counts.
            }
        }

        // Version 2: reaching Challenger wins the run. A run started there counts simulated points and goes on.
        private static void CheckChallenger(PokelolRunState run, string? tierBefore, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts, bool settled = false)
        {
            // LP settled late were won before what ended the run, or set it aside, since.
            var open = IsLive(run) || (settled && run.Status is "over" or "parked");
            if (run.Version < RulesV2 || run.SimulatedLp || run.Won || !open)
            {
                return;
            }

            if (tierBefore == "CHALLENGER" || PokelolRanks.NormTier(run.Rank?.Tier) != "CHALLENGER")
            {
                return;
            }

            var games = run.ValidGames - run.Games.Count(g => g.Valid && g.No > rec.No);
            run.Won = true;
            run.EndedOn = run.Status == "over" ? run.EndedOn ?? now : now;
            run.Status = "over";
            Log(run, "run_won", $"Challenger atteint en {games} games : la run est gagnée !", now, rec.No, tier: "CHALLENGER");
            toasts.Add(Toast("level", "Challenger !", $"La run est gagnée, en {games} games. Le sommet est à toi."));
        }

        // Version 2: the run is lost once the whole team has fallen, whatever waits on the PC. Before, once nobody
        // was left at all. A wheel still to spin can bring someone in.
        private static void CheckRunOver(PokelolRunState run, ISet<string>? ownedChampions, DateTime now, List<PokelolToast> toasts)
        {
            if (!IsLive(run))
            {
                return;
            }

            // Nobody left the player can pick while others are at the daycare or still stolen: they come back rather than leave the
            // run stuck.
            bool Stuck() => !TeamChamps(run).Any(c => c.Status == "alive" && PokelolRuleBook.CanPick(c, ownedChampions));
            if (run.Daycare is { Uids.Count: > 0 } && Stuck())
            {
                ReturnFromDaycare(run, null, now, now, toasts);
            }

            if (run.Rocket is not null && Stuck())
            {
                ReturnStolen(run, "de retour de chez la Team Rocket, juste à temps", null, now, toasts);
            }

            var teamRule = run.Version >= RulesV2;
            var standing = teamRule ? TeamChamps(run).Any(c => c.Status == "alive") : run.Champions.Any(c => c.Status == "alive");
            if (standing || run.Wheels.Any(w => w.Status is "ready" or "spun"))
            {
                return;
            }

            run.Status = "over";
            run.EndedOn = now;
            var pcLeft = teamRule && PcChamps(run).Any(c => c.Status == "alive");
            var why = pcLeft ? "Toute l’équipe est tombée (le PC ne compte pas)" : "Plus aucun champion en vie";
            Log(run, "run_over", $"{why} : fin de la run après {run.ValidGames} games", now);
            toasts.Add(Toast("death", "Fin de la run", $"{why}. Tu as tenu {run.ValidGames} games, le mémorial garde leur histoire."));
        }

        /// <summary>
        /// Champions still obtainable: never faced, and not already in the run.
        /// </summary>
        private static List<DataDragonChampion> FreshPool(PokelolRunState run, DataDragonCatalog catalog)
        {
            var taken = run.Faced.Concat(run.Champions.Select(c => c.Key)).ToHashSet();
            return catalog.Champions.Where(c => !taken.Contains(c.Key)).ToList();
        }

        private static PokelolWheel GetWheel(PokelolRunState run, string wheelId)
            => run.Wheels.FirstOrDefault(x => x.Id == wheelId) ?? Fail<PokelolWheel>("Roue introuvable.");

        // Past the placements, a round every RoundEveryLP won (losses take nothing back).
        private static void LpRounds(PokelolRunState run, PokelolGameRecord rec, List<PokelolToast> toasts, DateTime now)
        {
            if (rec.Placement || !rec.Win || (rec.LpDelta ?? 0) <= 0)
            {
                return;
            }

            run.Rounds.Progress += rec.LpDelta!.Value;
            while (run.Rounds.Progress >= run.Rules.RoundEveryLP)
            {
                run.Rounds.Progress -= run.Rules.RoundEveryLP;
                OpenRound(run, rec, toasts, now, $"{run.Rules.RoundEveryLP} LP gagnés : round de capture ouvert");
            }
        }

        private static void ApplyRank(PokelolRunState run, PokelolRank? reported, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts, bool seasonReset = false)
        {
            var prevAbs = PokelolRanks.AbsLp(run.Rank);
            PokelolRank? rankAfter;
            if (run.Mode == "normal" || run.SimulatedLp)
            {
                var pts = prevAbs ?? 0;
                int delta;
                if (run.Rules.NormalPoints == "flat")
                {
                    delta = rec.Win ? PokelolRuleBook.NormalFlat : -PokelolRuleBook.NormalFlat;
                }
                else
                {
                    var mmr = run.Mmr ?? pts;
                    delta = PokelolRuleBook.NormalPoints(pts, mmr, rec.Win);

                    // The MMR moves faster on a streak, like Riot's uncertainty.
                    var s = run.MmrStreak;
                    var same = rec.Win ? Math.Max(0, s) : Math.Max(0, -s);
                    var step = PokelolRuleBook.MmrStep(same);
                    run.Mmr = Math.Max(0, mmr + (rec.Win ? step : -step));
                    run.MmrStreak = rec.Win ? (s > 0 ? s + 1 : 1) : (s < 0 ? s - 1 : -1);
                    rec.MmrAfter = run.Mmr;
                }

                if (run.SimulatedLp)
                {
                    // Challenger already: the tier stays and the points are simulated.
                    var lp = run.Rank?.Lp ?? 0;
                    rankAfter = new PokelolRank { Tier = "CHALLENGER", Division = "I", Lp = Math.Max(0, lp + delta) };
                    rec.LpDelta = rankAfter.Lp - lp;
                }
                else
                {
                    rankAfter = PokelolRanks.VirtualRank(pts + delta);
                    rec.LpDelta = (PokelolRanks.AbsLp(rankAfter) ?? 0) - pts;
                }
            }
            else
            {
                rankAfter = reported is not null && PokelolRanks.NormTier(reported.Tier) is not null ? reported : null;
                if (rankAfter is null && rec.LpDelta is not null && prevAbs is not null)
                {
                    rankAfter = PokelolRanks.FromAbs(prevAbs.Value + rec.LpDelta.Value);
                }
            }

            if (rankAfter is not null)
            {
                rec.RankAfter = new PokelolRank { Tier = PokelolRanks.NormTier(rankAfter.Tier) ?? rankAfter.Tier, Division = rankAfter.Division, Lp = rankAfter.Lp };
                run.Rank = rec.RankAfter;
            }

            var curAbs = PokelolRanks.AbsLp(run.Rank);
            rec.AbsAfter = curAbs;
            if (!seasonReset && rec.LpDelta is null && prevAbs is not null && curAbs is not null && rankAfter is not null)
            {
                rec.LpDelta = curAbs - prevAbs;
            }

            if (curAbs is not null)
            {
                run.PeakAbs = Math.Max(run.PeakAbs ?? curAbs.Value, curAbs.Value);
            }

            if (rankAfter is not null && rec.RankAfter is not null)
            {
                if (!seasonReset)
                {
                    var before = prevAbs is not null ? PokelolRanks.FromAbs(prevAbs.Value) : null;
                    if (before is not null && PokelolRanks.NormTier(before.Tier) != rec.RankAfter.Tier && (curAbs ?? 0) > prevAbs)
                    {
                        rec.RankUp = rec.RankAfter.Tier;
                    }
                }

                GrantBadges(run, run.Rank!, now, prevAbs is null || seasonReset, rec.No, toasts);
            }
        }

        /// <summary>
        /// Affinity: +1 for the champion played, -1 for the rest of the team. At the limit the champion rests for a
        /// few games (it cannot be played), then comes back one point under it. At 0 the neglect counter runs: sad
        /// from NeglectAfter, then a chance to leave at each game (LeaveChances, rules from 2026-12-12), gone at
        /// LeaveAfter (for sure at 100 %). A champion the player does not own loses its point every other game
        /// (UnownedHalfDecay, rules from 2026-12-12).
        /// </summary>
        private static void UpdateAffinity(PokelolRunState run, PokelolGameRecord rec, ISet<string>? ownedChampions, DateTime now, List<PokelolToast> toasts)
        {
            var r = run.Rules;
            foreach (var c in TeamChamps(run).Where(c => c.Status == "alive"))
            {
                var limit = PokelolRuleBook.ObedienceLimitOf(r, c);
                if (c.Uid == rec.Uid)
                {
                    c.Idle = 0;
                    c.Sad = false;
                    c.HalfDecay = false;
                    c.Affinity = Math.Min(limit > 0 ? limit : 99, c.Affinity + Tires(rec.Region));

                    // Played while resting: nobody else could be (PokelolRuleBook.BlockedByRest: resting too, or not owned in
                    // League), the rest goes on.
                    if (c.RestLeft > 0)
                    {
                        continue;
                    }

                    // No rest while nobody else of the team could be played: it would block every game, and a rest
                    // only ends on games that count. It starts at the next game played with a teammate to fall back on.
                    if (limit > 0 && !PokelolRuleBook.IsPrivileged(run, c.Shiny) && c.Affinity >= limit && r.RestGames > 0 && PokelolRuleBook.HasOtherPlayable(run, c, ownedChampions))
                    {
                        c.RestLeft = r.RestGames;
                        var games = $"{r.RestGames} game{(r.RestGames > 1 ? "s" : string.Empty)}";
                        Log(run, "rest", $"{Short(c)} a atteint {limit} d’affinité : il se repose {games}, impossible de le jouer", now, rec.No, c.Uid);
                        toasts.Add(Toast("warn", $"{Short(c)} se repose", $"{limit} d’affinité : bloqué·e pendant {games} qui comptent, puis retour à {limit - 1}.", c.ChampionId));
                    }

                    continue;
                }

                if (c.RestLeft > 0)
                {
                    // Resting: the games played without it count down, and its affinity waits.
                    c.RestLeft--;
                    if (c.RestLeft == 0)
                    {
                        c.Affinity = Math.Max(0, limit - 1);
                        Log(run, "rest", $"{Short(c)} a fini de se reposer : de retour, affinité {c.Affinity}", now, rec.No, c.Uid);
                        toasts.Add(Toast("info", $"{Short(c)} est de retour", $"Repos terminé : jouable à nouveau, affinité {c.Affinity}.", c.ChampionId));
                    }

                    continue;
                }

                if (rec.Region?.Id == "friends")
                {
                    continue;
                }

                var before = c.Affinity;
                PokelolRuleBook.Decay(r, c, ownedChampions, HeldIn(c, LaunchedOn(rec)) == "sootheBell");

                // Affinity does not count for a shiny (before rules version 6), and the game it drops to 0 does not count either.
                if (PokelolRuleBook.IsPrivileged(run, c.Shiny) || before > 0)
                {
                    continue;
                }

                c.Idle++;
                var roll = PokelolRandom.Hash01($"leave:{rec.GameId}:{c.Uid}") * 100;
                var leaves = r.LeaveChance >= 100 || roll < r.LeaveChance;
                var atLast = r.LeaveAfter > 0 && c.Idle >= r.LeaveAfter;
                var chance = atLast ? 0 : PokelolRuleBook.LeaveChanceAt(r, c.Idle);
                if ((atLast && leaves) || (chance > 0 && roll < chance))
                {
                    Bury(run, c, "neglect", rec.No, null, null, now);
                    var risked = atLast ? string.Empty : $", {chance} % de risque";
                    Log(run, "gone", $"{Short(c)} se sent délaissé·e et quitte l’équipe ({c.Idle} games à 0 d’affinité{risked})", now, rec.No, c.Uid);
                    toasts.Add(Toast("death", $"{Short(c)} est parti·e", $"{c.Idle} games sans être joué·e à 0 d’affinité", c.ChampionId));
                    continue;
                }

                if (r.NeglectAfter > 0 && c.Idle >= r.NeglectAfter && !c.Sad)
                {
                    c.Sad = true;
                    var count = r.LeaveAfter > 0 ? $"{c.Idle}/{r.LeaveAfter}" : $"{c.Idle} games à 0 d’affinité";
                    Log(run, "neglect", $"{Short(c)} est triste ({count})", now, rec.No, c.Uid);
                }

                var risk = PokelolRuleBook.LeaveRisks(run, c).FirstOrDefault();
                var nextRisked = PokelolRuleBook.LeaveChanceAt(r, c.Idle + 1) > 0;
                if (risk is not null && (c.Idle == r.NeglectAfter || nextRisked || c.Idle >= (r.LeaveAfter > 0 ? r.LeaveAfter : 99) - 2))
                {
                    toasts.Add(Toast("warn", $"{Short(c)} : {risk.Short.ToLowerInvariant()}", risk.Fix, c.ChampionId));
                }
            }
        }

        // On the PC a champion never leaves (since 2026-12-10, whatever PcLeaveAfter says): every counted game takes one
        // affinity point, down to 0 and no lower — no neglect counter, no sadness there. A resting one's affinity waits. One
        // the player does not own loses its point every other game, as in the team. The champions stolen cool down the same.
        private static void PcAffinity(PokelolRunState run, PokelolGameRecord rec, ISet<string>? ownedChampions)
        {
            foreach (var c in PcChamps(run).Where(c => c.Status == "alive").Concat(TeamChamps(run).Where(c => c.Status == "stolen")).Where(c => c.RestLeft == 0 && c.Affinity > 0))
            {
                PokelolRuleBook.Decay(run.Rules, c, ownedChampions, HeldIn(c, LaunchedOn(rec)) == "sootheBell");
            }
        }

        // Why a living champion of the team could not be picked in a game played off the team.
        private static string WhyNotPicked(PokelolChampion c, PokelolNormalizedGame g, ISet<string>? ownedChampions) => c switch
        {
            _ when g.EnemyBans.Contains(c.Key) || g.TeamBans.Contains(c.Key) => "banni",
            _ when !PokelolRuleBook.CanPick(c, ownedChampions) => "non possédé",
            _ when g.Taken.Contains(c.Key) => "déjà pris",
            _ when PokelolRuleBook.IsResting(c) => "au repos",
            _ => "gelé",
        };

        // What a game that counts adds to the champion that played it.
        private static void RecordStats(PokelolChampion played, PokelolGameRecord rec)
        {
            played.RenameOpen = false;
            played.PcIdle = 0;
            played.History.Add(rec.No);
            var st = played.Stats;
            st.Games++;
            st.Wins += rec.Win ? 1 : 0;
            st.Losses += rec.Win ? 0 : 1;
            st.Mvps = (st.Mvps ?? 0) + (rec.Mvp ? 1 : 0);
            st.Kills += rec.Kills;
            st.Deaths += rec.Deaths;
            st.Assists += rec.Assists;
            st.Cs += rec.Cs;
            st.Damage += rec.Damage;
            st.Vision += rec.Vision;
            st.Duration += rec.Duration;
            st.Lp += rec.LpDelta ?? 0;
        }

        private static void ApplyStreakBonus(PokelolRunState run, PokelolGameRecord rec, PokelolContext ctx, List<PokelolToast> toasts)
        {
            var bonus = PokelolRuleBook.StreakBonus(run.Streak, run.Version);
            if (bonus is null)
            {
                return;
            }

            var b = bonus.Value;
            run.Gold += b.Gold;
            GiveTeamChanges(run, b.TeamChanges, ctx.Now);
            if (b.Egg is not null)
            {
                run.Inventory[b.Egg] = Count(run.Inventory, b.Egg) + 1;
            }

            rec.StreakBonus = b.Text;
            Log(run, "streak", $"Série de {run.Streak} victoires : {b.Text}", ctx.Now, rec.No);
            toasts.Add(Toast("capture", $"Série de {run.Streak} !", $"Bonus : {b.Text}"));
        }

        /// <summary>
        /// Level 1: items and runes imposed. The build comes from OP.GG, from the player killed (kill drop), or
        /// from the first game respecting the archetype, and fills up to six items. A shiny plays what it wants before rules
        /// version 6.
        /// </summary>
        private static void CheckKit(PokelolRunState run, PokelolChampion c, PokelolGameRecord rec, DataDragonCatalog catalog, DateTime now, List<PokelolToast> toasts)
        {
            if (!run.Rules.CheckBuild || PokelolRuleBook.IsPrivileged(run, c.Shiny))
            {
                return;
            }

            // Its extra items could be chosen again up to this game.
            c.ExtraItemsOpen = false;

            // A game played support keeps its support item whatever the build: it is neither judged nor recorded.
            var judged = rec.Position == "UTILITY" && !PokelolArchetypes.IsSupportArchetype(c.Build)
                ? rec.Items.Where(id => !PokelolArchetypes.IsSupportItem(id, catalog)).ToList()
                : rec.Items;
            judged = WithoutObjectiveItem(judged, c, rec.Event);
            var done = PokelolArchetypes.FinishedOf(judged, catalog);
            var ks = rec.Perks?.Keystone;
            var label = PokelolArchetypes.FairLabel(judged, catalog, c.Build);

            void Record(bool second, string what)
            {
                var kit = new PokelolKit { Items = done.Take(6).ToList(), Keystone = ks, Page = rec.Perks, From = "game", Game = rec.No, Recorded = true };
                if (second)
                {
                    c.Kit2 = kit;
                }
                else
                {
                    c.Kit = kit;

                    // The archetype drawn with the champion never changes; a game only names it when none was drawn.
                    c.Build ??= PokelolArchetypes.ForKit(label, kit.Items, catalog);
                }

                c.PendingRecord = null;
                Log(run, "build", $"{Short(c)} : {what} enregistré ({done.Count} objet{(done.Count > 1 ? "s" : string.Empty)}{(ks is not null ? " + rune majeure" : string.Empty)})", now, rec.No, c.Uid);
            }

            if (c.PendingRecord == "build")
            {
                // Level 5: the six items change, whatever they are; the archetype, hence the runes, and the extra
                // items stay.
                var items = done.Where(id => !c.ExtraItems.Contains(id)).Take(6).ToList();
                c.Kit = new PokelolKit { Items = items, Keystone = c.Kit.Keystone, Page = c.Kit.Page, From = "game", Game = rec.No, Recorded = true };
                c.PendingRecord = null;
                Log(run, "build", $"{Short(c)} : nouveau build enregistré ({items.Count} objet{(items.Count > 1 ? "s" : string.Empty)}, archétype et runes inchangés)", now, rec.No, c.Uid);
                return;
            }

            if (c.PendingRecord == "second")
            {
                Record(true, "2e build");
                if (run.Version >= RulesV6 && c.ExtraItems.Any(x => x > 0))
                {
                    c.ExtraItemsOpen = true;
                    toasts.Add(Toast("info", $"{Short(c)} : objets en plus à revoir", "Son 2e build est fixé : tu peux changer ses objets en plus avant sa prochaine game, pour éviter les doublons.", c.ChampionId));
                }

                return;
            }

            var penaltyText = run.Rules.BuildPenalty == "noReward" ? " : pas de niveau ni d’or pour cette game" : string.Empty;
            var archOk = PokelolArchetypes.BuildOk(c.Build, label);
            if (!c.Kit.Recorded)
            {
                // No base build yet (OP.GG unreachable): the archetype is imposed, and the first game respecting it fixes the build.
                if (archOk == false)
                {
                    rec.BuildCheck = new PokelolBuildCheck { Ok = false, Archetype = c.Build, Actual = label };
                    Log(run, "warning", $"Build non respecté : archétype {c.Build} imposé, {label} joué{penaltyText}", now, rec.No, c.Uid);
                    toasts.Add(Toast("warn", "Archétype non respecté", $"{c.Build} imposé, {label} joué{penaltyText}", c.ChampionId));
                    return;
                }

                if (done.Count > 0)
                {
                    Record(false, "build imposé");
                }

                return;
            }

            // From version 6 a game is judged on the one build it plays, before on the two together.
            var single = run.Version >= RulesV6;
            var kitNow = single ? PlayedKit(c, done, catalog) : c.Kit;
            var other = single ? null : c.Kit2;

            // The build fills up to six items over the first games: only while the archetype is respected, but for the free
            // places of a build recorded from a player (version 6), where anything goes.
            if (kitNow.Items.Count < 6 && (archOk != false || (single && kitNow.From is "kill" or "game")))
            {
                foreach (var id in done)
                {
                    var known = kitNow.Items.Concat(other?.Items ?? new List<int>()).Concat(c.ExtraItems.Where(x => x > 0)).ToHashSet();
                    if (kitNow.Items.Count < 6 && !PokelolArchetypes.InBuildTree(id, known, catalog))
                    {
                        kitNow.Items.Add(id);
                    }
                }
            }

            kitNow.Keystone ??= ks;
            if ((kitNow.Page is null || kitNow.Page.Perks.Count == 0) && rec.Perks is not null)
            {
                kitNow.Page = rec.Perks;
            }

            var allowedKeystones = new[] { c.Kit.Keystone, c.Kit2?.Keystone, c.ExtraKeystone }.Where(x => x is not null).ToList();
            var badItems = ItemsOutside(done, new[] { kitNow.Items, other?.Items ?? new List<int>() }, c.ExtraItems, catalog);
            int? badKeystone = ks is not null && allowedKeystones.Count > 0 && !allowedKeystones.Contains(ks) ? ks : null;

            // Version 2: the whole rune page is imposed too.
            var whole = run.Version >= RulesV2;
            var badRunes = whole && badKeystone is null && rec.Perks is not null && !PageOk(rec.Perks, c);

            rec.BuildCheck = new PokelolBuildCheck
            {
                Ok = badItems.Count == 0 && badKeystone is null && !badRunes,
                BadItems = badItems,
                BadKeystone = badKeystone,
                BadRunes = badRunes,
                Actual = label,
            };
            if (!rec.BuildCheck.Ok)
            {
                var parts = new List<string>();
                if (badItems.Count > 0)
                {
                    var where = single && c.Kit2 is not null ? $"hors du {(kitNow == c.Kit ? "1er" : "2e")} build" : "hors build";
                    parts.Add($"{badItems.Count} objet{(badItems.Count > 1 ? "s" : string.Empty)} {where} ({string.Join(", ", badItems.Select(id => catalog.Item(id)?.Name ?? id.ToString()))})");
                }

                if (badKeystone is not null)
                {
                    parts.Add("rune majeure différente");
                }

                if (badRunes)
                {
                    parts.Add("page de runes différente");
                }

                var what = string.Join(" et ", parts);
                Log(run, "warning", $"Build non respecté : {what}{penaltyText}", now, rec.No, c.Uid);
                toasts.Add(Toast("warn", "Build non respecté", $"{what}{penaltyText}", c.ChampionId));
            }
        }

        /// <summary>
        /// Each kill on a champion may drop it, with the exact build of the player killed (items and runes): the chance
        /// grows with each takedown on the same champion, and a game played support rolls its assists too.
        /// </summary>
        private static void KillDrops(PokelolRunState run, PokelolGameRecord rec, PokelolNormalizedGame g, PokelolChampion? played, PokelolContext ctx, List<PokelolToast> toasts)
        {
            var owned = run.Champions.Select(c => c.Key).ToHashSet();
            var factor = PokelolRuleBook.DropFactor(run, played, LaunchedOn(g));
            var ball = BallTarget(run, rec, g, owned);
            foreach (var e in rec.Enemies)
            {
                var rolls = PokelolRuleBook.DropRolls(run.Rules, e.KillsByMe, e.AssistsByMe, rec.Position);
                if (owned.Contains(e.Key) || rolls == 0 || factor == 0)
                {
                    continue;
                }

                // The luck of the takedowns first: a ball is only spent on a champion that would have got away.
                var hit = PokelolRuleBook.DropHit(run.Rules, rec.GameId, e.Key, rolls, factor);
                var thrown = hit == 0 && e.Key == ball;
                if (thrown)
                {
                    hit = 1;
                    run.BallArmed = false;
                }

                if (hit == 0)
                {
                    continue;
                }

                var meta = ctx.Catalog.ChampionByKey(e.Key);
                var shiny = ShinyRoll(run.Rules, PokelolRandom.Hash01($"shiny:{rec.GameId}:{e.Key}"));
                var skin = shiny && run.Version >= RulesV5 ? NewSkin(run, meta, true, ctx) : CapturedSkin(run, rec, e.Key, meta, ctx.OwnedSkins);
                var items = ctx.Catalog.Items.Count > 0 ? PokelolArchetypes.FinishedOf(e.Items, ctx.Catalog) : e.Items.Where(x => x > 0).ToList();
                var kit = items.Take(6).ToList();

                // The archetype of the build it comes with: a support quest item the victim had not finished is not in
                // it, so neither is a damage support archetype.
                var build = PokelolArchetypes.ForKit(PokelolArchetypes.ClassifyItems(kit, ctx.Catalog) ?? e.Build, kit, ctx.Catalog);
                var ch = MakeChampion(
                    run,
                    new PokelolStarterOption
                    {
                        ChampionId = e.Id ?? meta?.Id ?? string.Empty,
                        Key = e.Key,
                        Name = e.Name,
                        Title = meta?.Title ?? string.Empty,
                        SkinNum = skin.Num,
                        SkinName = skin.Name,
                        SkinPending = skin.Pending,
                        Shiny = shiny,
                        Build = build,
                        Kit = new PokelolKit { Items = kit, Keystone = e.Perks?.Keystone, Page = e.Perks, From = "kill", Victim = e.Name },
                    },
                    "kill",
                    null,
                    ctx.Now,
                    rec.No);
                var dest = Place(run, ch);
                owned.Add(e.Key);
                rec.Drops.Add(new PokelolDrop { Uid = ch.Uid, Key = e.Key, Id = ch.ChampionId, Name = e.Name, Shiny = shiny, Kill = hit });
                var on = thrown ? "Capture à la Poké Ball" : hit > e.KillsByMe ? "Drop sur assist" : "Drop sur kill";
                Log(run, "drop", $"{on} : {e.Name}{(shiny ? " ✦ SHINY" : string.Empty)} (build du joueur, {(dest == "team" ? "dans l’équipe" : "au PC")})", ctx.Now, rec.No, ch.Uid);
                var skinText = skin.Num > 0 ? $" · {skin.Name}" : string.Empty;
                toasts.Add(Toast("drop", $"{(shiny ? "✦ SHINY ! " : string.Empty)}{e.Name} droppé·e !", $"Avec le build exact du joueur{skinText} · {(dest == "team" ? "rejoint l’équipe" : "rangé·e au PC")}", ch.ChampionId, ch.Uid, shiny));
            }
        }

        // The skin of a champion dropped on a kill: the one it wore in that game when the player owns it (only the
        // client knows it, through the bridge), the base skin otherwise.
        private static (int Num, string Name, bool Pending) CapturedSkin(PokelolRunState run, PokelolGameRecord rec, string key, DataDragonChampion? meta, Dictionary<string, List<int>>? owned)
        {
            var live = run.LiveSkins;
            if (live is null || live.GameId != rec.GameId || !live.Skins.TryGetValue(key, out var num) || num <= 0)
            {
                return (0, BaseSkinName, false);
            }

            var known = meta?.Skins.FirstOrDefault(s => s.Num == num);
            var mine = owned is not null && owned.TryGetValue(key, out var nums) && nums.Contains(num);
            return known is not null && mine ? (num, known.Name, false) : (0, BaseSkinName, false);
        }

        // The event of the next game that counts: the capture game when a round is open or the run is in its
        // placements, else a rare double XP or objective (none from 2026-12-12 to 2026-12-13: they paid too much as
        // they came on nearly every game).
        private static void PlanNextEvent(PokelolRunState run)
        {
            if (!IsLive(run))
            {
                run.NextEvent = null;
                return;
            }

            run.NextEvent = NextIsCapture(run) ? PokelolRuleBook.CaptureEvent() : DrawEventFor(run, run.ValidGames);
        }

        // The capture rounds open when a game started: the one of the tall grass is for the games launched on that path.
        private static int RoundsFor(PokelolRunState run, DateTime launchedOn)
            => run.Rounds.Pending - (run.Path is { Kind: "grass", Left: PathGames } grass && launchedOn < grass.On ? 1 : 0);

        // The event of the game played once the run counts `validGames` valid games, when it is not a capture game:
        // derived from the run and the game's number, so every read announces the same.
        private static PokelolGameEvent? DrawEventFor(PokelolRunState run, int validGames)
        {
            var i = 0;
            double Rng() => PokelolRandom.Hash01($"event:{run.Id}:{validGames}:{i++}");
            return PokelolRuleBook.DrawEvent(run.Rules, run.Version >= RulesV5, Rng);
        }

        private static PokelolGameEvent? CopyEvent(PokelolGameEvent? ev) => ev is null
            ? null
            : new PokelolGameEvent
            {
                Kind = ev.Kind,
                Type = ev.Type,
                N = ev.N,
                Label = ev.Label,
                Gold = ev.Gold,
                Item = ev.Item,
                Reward = ev.Reward,
            };

        private static PokelolKit CopyKit(PokelolKit kit) => new PokelolKit
        {
            Items = kit.Items.ToList(),
            Keystone = kit.Keystone,
            Page = kit.Page,
            From = kit.From,
            Role = kit.Role,
            Victim = kit.Victim,
            Game = kit.Game,
            Recorded = kit.Recorded,
        };

        // The finished items of a game outside the builds it must respect. Part of a build is enough, a component or an
        // upgrade of one of its items respects it too, and the order does not matter; once every item of one build is
        // there, extra ones (a long game) are allowed. A support item outside the build is forgiven (a game where the
        // player ended up support) until six other items are finished.
        private static List<int> ItemsOutside(List<int> done, IEnumerable<List<int>> builds, IEnumerable<int> extra, DataDragonCatalog catalog)
        {
            var lists = builds.Where(b => b.Count > 0).ToList();
            bool Built(List<int> list) => list.All(a => done.Any(d => PokelolArchetypes.InBuildTree(d, new HashSet<int> { a }, catalog)));
            if (lists.Any(Built))
            {
                return new List<int>();
            }

            var allowed = lists.SelectMany(x => x).Concat(extra.Where(x => x > 0)).ToHashSet();
            var full = done.Count(id => !PokelolArchetypes.IsSupportItem(id, catalog)) >= 6;
            return done.Where(id => !PokelolArchetypes.InBuildTree(id, allowed, catalog) && (full || !PokelolArchetypes.IsSupportItem(id, catalog))).ToList();
        }

        // The rune page played against the pages imposed (the champion's build, its second one and the level 3 second
        // page). The page of the same keystone is compared whole: both trees, the five other runes in any order and the
        // three shards. A keystone allowed alone, without its page (a level 2 change or a level 3 second keystone
        // chosen before whole pages), frees the trees and runes, the shards stay.
        // A page known only by its keystone, or a game whose page is incomplete, is not judged here.
        private static bool PageOk(PokelolRunePage played, PokelolChampion c)
        {
            var pages = new[] { c.Kit.Page, c.Kit2?.Page, c.ExtraPage }.Where(p => p is not null && p.Perks.Count >= 6).Select(p => p!).ToList();
            if (pages.Count == 0 || played.Perks.Count < 6)
            {
                return true;
            }

            static HashSet<int> Primary(PokelolRunePage p) => p.Perks.Skip(1).Take(3).ToHashSet();
            static HashSet<int> Secondary(PokelolRunePage p) => p.Perks.Skip(4).Take(2).ToHashSet();
            bool ShardsOk(PokelolRunePage q) => q.Shards.Count == 0 || played.Shards.Count == 0 || played.Shards.SequenceEqual(q.Shards);

            var same = pages.Where(q => q.Keystone == played.Keystone).ToList();
            if (same.Count == 0)
            {
                return pages.Any(ShardsOk);
            }

            return same.Any(q => played.Primary == q.Primary
                && played.Sub == q.Sub
                && Primary(played).SetEquals(Primary(q))
                && Secondary(played).SetEquals(Secondary(q))
                && ShardsOk(q));
        }

        // The second life of an evolved champion: back to what it was before evolving, at level 1.
        private static void Devolve(PokelolRunState run, PokelolChampion c, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            var pre = c.PreEvolution!;
            c.SkinNum = pre.SkinNum;
            c.SkinName = pre.SkinName;
            c.SkinPending = false;
            c.Build = pre.Build;
            c.Kit = CopyKit(pre.Kit);
            c.Kit2 = null;
            c.ExtraItems = new List<int>();
            c.ExtraKeystone = null;
            c.ExtraPage = null;
            c.PerksUsed = new PokelolPerksUsed();
            c.PendingRecord = null;
            c.Level = 1;
            c.Affinity = StartAffinity(run, c.Shiny);
            c.PreEvolution = null;
            rec.Devolved = true;
            Log(run, "devolve", $"{Short(c)} tombe mais perd son évolution : retour au niveau 1, ancien skin, ancien build", now, rec.No, c.Uid);
            toasts.Add(Toast("death", $"{Short(c)} perd son évolution", "Sa 2e vie est consommée : retour au niveau 1, tel qu’il était avant d’évoluer.", c.ChampionId));
        }

        private static void BuildWheel(PokelolRunState run, PokelolGameRecord rec, DataDragonCatalog catalog, List<PokelolToast> toasts, DateTime now)
        {
            // Every champion never faced is already in the run: the wheel falls back to every champion not in it.
            var pool = FreshPool(run, catalog);
            var any = pool.Count == 0;
            if (any)
            {
                var inRun = run.Champions.Select(c => c.Key).ToHashSet();
                pool = catalog.Champions.Where(c => !inRun.Contains(c.Key)).ToList();
            }

            if (pool.Count == 0)
            {
                rec.CaptureResult = "none";
                Log(run, "capture_lost", "Game de capture gagnée, mais tous les champions sont déjà dans la run", now, rec.No);
                return;
            }

            run.Wheels.Add(new PokelolWheel
            {
                Id = $"w{++run.Seq}",
                Kind = any ? "any" : "capture",
                GameNo = rec.No,
                CreatedOn = now,
                Status = "ready",
                Candidates = pool.Select(c => new PokelolWheelCandidate { Key = c.Key, Id = c.Id, Name = c.Name, Title = c.Title }).ToList(),
            });
            rec.CaptureResult = "wheel";
            var plural = pool.Count > 1 ? "s" : string.Empty;
            var n = any ? $"{pool.Count} champion{plural} pas encore dans la run (tous ceux jamais affrontés y sont déjà)" : $"{pool.Count} champion{plural} jamais affronté{plural}";
            Log(run, "capture_ready", $"Game de capture gagnée : roue de {n}", now, rec.No);
            toasts.Add(Toast("capture", "Game de capture gagnée !", $"La roue t’attend : {n}"));
        }

        private static PokelolEngineException TraitsUnavailable()
            => new PokelolEngineException("Les postes et régions des champions sont indisponibles pour l’instant : réessaie dans un moment.", 503);

        // A parent the player chose: alive in the run, and past its last egg's wait.
        private static PokelolChampion EggParentOrFail(PokelolRunState run, string uid)
        {
            var c = GetChamp(run, uid);
            if (c is null || c.Status != "alive")
            {
                Fail("Un parent doit être un champion en vie de ta run.");
            }

            if (!PokelolRuleBook.CanParentEgg(run, c!))
            {
                Fail($"{Short(c!)} est déjà parent d’un œuf récent : encore {PokelolRuleBook.EggWait(run, c!)} game(s) à attendre.");
            }

            return c!;
        }

        private static PokelolEggParent EggParentOf(PokelolChampion champion, string how, PokelolTraits traits)
        {
            var region = traits.RegionOf(champion.Key);
            return new PokelolEggParent
            {
                Uid = champion.Uid,
                Key = champion.Key,
                ChampionId = champion.ChampionId,
                Name = champion.Name,
                Role = traits.RoleOf(champion.Key),
                Region = region,
                RegionName = region is null ? null : traits.RegionName(region),
                How = how,
            };
        }

        // What may hatch: any champion not yet in the run that shares a parent's main position or region.
        private static (List<string> Roles, List<string> Regions, List<string> Pool) EggPool(PokelolRunState run, IReadOnlyList<PokelolEggParent> parents, PokelolTraits traits, DataDragonCatalog catalog)
        {
            var roles = parents.Select(x => x.Role).OfType<string>().Distinct().ToList();
            var regions = parents.Select(x => x.Region).OfType<string>().Distinct().ToList();
            var owned = run.Champions.Select(c => c.Key).ToHashSet();
            var pool = catalog.Champions
                .Where(c => !owned.Contains(c.Key))
                .Where(c => (traits.RoleOf(c.Key) is string r && roles.Contains(r)) || (traits.RegionOf(c.Key) is string g && regions.Contains(g)))
                .Select(c => c.Key)
                .OrderBy(k => k, StringComparer.Ordinal)
                .ToList();
            return (roles, regions, pool);
        }

        private static PokelolEgg NewEgg(PokelolRunState run, PokelolShopItem item, IReadOnlyList<string>? chosenUids, PokelolContext ctx, int? gameNo)
        {
            var cooldown = run.Rules.EggCooldown;
            var available = run.Champions.Where(c => PokelolRuleBook.CanParentEgg(run, c)).ToList();

            // The parents: the chosen ones first, then a draw among the run's other available champions.
            var chosen = (chosenUids ?? Array.Empty<string>()).Where(u => !string.IsNullOrWhiteSpace(u)).Distinct().ToList();
            if (chosen.Count != item.ChosenParents)
            {
                Fail(item.ChosenParents switch
                {
                    0 => "Les parents de cet œuf sont tirés au sort : n’en choisis aucun.",
                    1 => "Choisis un parent : l’autre sera tiré au sort.",
                    _ => "Choisis les deux parents.",
                });
            }

            var picked = chosen.Select(uid => (Champion: EggParentOrFail(run, uid), How: "chosen")).ToList();
            while (picked.Count < 2)
            {
                var rest = available.Where(c => picked.All(x => x.Champion.Uid != c.Uid)).ToList();
                if (rest.Count == 0)
                {
                    Fail($"Il faut deux champions en vie qui n’ont pas été parents d’un œuf depuis {cooldown} games.");
                }

                picked.Add((rest[ctx.Rng.Next(rest.Count)], "random"));
            }

            var egg = LayEgg(run, item.Egg ?? "common", item.Name, picked, ctx);
            if (egg.Pool.Count == 0)
            {
                Fail($"Aucun champion hors de ta run ne partage le poste ou la région de {Names(picked.Select(x => x.Champion))}.");
            }

            egg.CreatedGame = gameNo;
            run.Eggs.Add(egg);
            var names = string.Join(" × ", egg.Parents.Select(x => x.Name));
            Log(run, "egg", $"{egg.Name} ({names}) mis à couver : {string.Join(" · ", egg.Goals.Select(g => g.Label))}", ctx.Now);
            return egg;
        }

        // An egg of these champions, from the shop or the daycare: not in the incubator yet.
        private static PokelolEgg LayEgg(PokelolRunState run, string rarity, string name, IReadOnlyList<(PokelolChampion Champion, string How)> from, PokelolContext ctx)
        {
            var traits = ctx.Traits ?? throw TraitsUnavailable();
            var parents = from.Select(x => EggParentOf(x.Champion, x.How, traits)).ToList();
            var (roles, regions, pool) = EggPool(run, parents, traits, ctx.Catalog);
            if (run.Version >= RulesV6)
            {
                parents.ForEach(p => p.Pool = EggPool(run, new[] { p }, traits, ctx.Catalog).Pool);
            }

            foreach (var (champion, _) in from)
            {
                champion.EggCooldownUntil = run.ValidGames + run.Rules.EggCooldown;
            }

            return new PokelolEgg
            {
                Id = $"e{++run.Seq}",
                Rarity = rarity,
                Name = name,
                Parents = parents,
                Roles = roles,
                Regions = regions.Select(traits.RegionName).ToList(),
                Pool = pool,
                Goals = run.Version >= RulesV6 ? ParentGoals(parents) : EggGoals(parents, traits, ctx),
                Status = "incubating",
                CreatedOn = ctx.Now,
            };
        }

        // From version 6: one game to win with each parent.
        private static List<PokelolEggGoal> ParentGoals(List<PokelolEggParent> parents) => parents.Select(parent =>
        {
            var goal = new PokelolEggGoal { Type = "parent_win", ParentUid = parent.Uid, Keys = new List<string> { parent.Key }, Subject = parent.Name };
            goal.Label = PokelolRuleBook.EggGoalLabel(goal);
            return goal;
        }).ToList();

        // From version 6, the first game with each parent settles its goal: a parent whose game is lost, or who is gone before
        // playing it, passes nothing on. Says whether the egg is ready: it hatches either way.
        private static bool ParentGames(PokelolRunState run, PokelolEgg egg, PokelolGameRecord rec, DateTime now)
        {
            foreach (var goal in egg.Goals.Where(g => !g.Done && !g.Lost))
            {
                var played = goal.ParentUid == rec.Uid;
                if (played && rec.Win)
                {
                    (goal.Done, goal.Progress) = (true, goal.Target);
                    Log(run, "egg", $"{egg.Name} : objectif rempli ({goal.Label})", now, rec.No);
                }
                else if (played || GetChamp(run, goal.ParentUid!)?.Status is not ("alive" or "stolen" or "daycare"))
                {
                    goal.Lost = true;
                    Log(run, "egg", $"{egg.Name} : {(played ? "game perdue avec" : "plus de game possible avec")} {goal.Subject}, l’œuf ne tiendra pas forcément de lui", now, rec.No);
                }
            }

            var heirs = egg.Parents.Where(p => egg.Goals.All(g => !g.Lost || g.ParentUid != p.Uid)).ToList();
            egg.Roles = heirs.Select(p => p.Role).OfType<string>().Distinct().ToList();
            egg.Regions = heirs.Select(p => p.RegionName).OfType<string>().Distinct().ToList();
            egg.Pool = heirs.SelectMany(p => p.Pool).Distinct().OrderBy(k => k, StringComparer.Ordinal).ToList();
            return egg.Goals.All(g => g.Done || g.Lost);
        }

        // Before version 6, two goals, one about each parent: playing it, its region or its position. Now and then the second
        // one asks for a win with each of them instead.
        private static List<PokelolEggGoal> EggGoals(List<PokelolEggParent> parents, PokelolTraits traits, PokelolContext ctx)
        {
            var goals = new List<PokelolEggGoal>();
            foreach (var parent in parents)
            {
                var options = new List<PokelolEggGoal>
                {
                    new PokelolEggGoal { Type = "parent_win", ParentUid = parent.Uid, Keys = new List<string> { parent.Key }, Subject = parent.Name },
                    new PokelolEggGoal { Type = "parent_kills", N = 7, ParentUid = parent.Uid, Keys = new List<string> { parent.Key }, Subject = parent.Name },
                    new PokelolEggGoal { Type = "parent_kda", N = 4, ParentUid = parent.Uid, Keys = new List<string> { parent.Key }, Subject = parent.Name },
                };
                if (parent.Region is not null)
                {
                    var keys = traits.Regions.Where(x => x.Value == parent.Region).Select(x => x.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
                    options.Add(new PokelolEggGoal { Type = "region_win", Target = 2, Keys = keys, Subject = parent.RegionName });
                }

                var position = PokelolRuleBook.RiotPosition(parent.Role);
                if (position is not null)
                {
                    options.Add(new PokelolEggGoal { Type = "role_win", Target = 2, Position = position, Subject = PokelolRuleBook.PositionLabel(parent.Role!) });
                }

                // Not twice the same kind of goal (nor twice the same region or position) on one egg.
                var fresh = options.Where(o => goals.All(g => g.Type != o.Type)).ToList();
                goals.Add((fresh.Count > 0 ? fresh : options)[ctx.Rng.Next((fresh.Count > 0 ? fresh : options).Count)]);
            }

            if (parents.Count == 2 && parents[0].Key != parents[1].Key && ctx.Rng.NextDouble() < 0.25)
            {
                goals[1] = new PokelolEggGoal
                {
                    Type = "duo",
                    Target = 2,
                    Keys = parents.Select(x => x.Key).ToList(),
                    Subject = $"{parents[0].Name} et {parents[1].Name}",
                };
            }

            foreach (var goal in goals)
            {
                goal.Label = PokelolRuleBook.EggGoalLabel(goal);
            }

            return goals;
        }

        private static void EggsProgress(PokelolRunState run, PokelolGameRecord rec, DateTime launchedOn, PokelolContext ctx, List<PokelolToast> toasts)
        {
            foreach (var egg in run.Eggs.ToList())
            {
                if (egg.Status != "incubating" || egg.CreatedGame == rec.No)
                {
                    continue;
                }

                if (run.Version >= RulesV6)
                {
                    // A game already going on when the egg was laid is not judged.
                    if (launchedOn >= egg.CreatedOn && ParentGames(run, egg, rec, ctx.Now))
                    {
                        Hatch(run, egg, ctx, toasts, rec.No);
                    }

                    continue;
                }

                var kda = (rec.Kills + rec.Assists) / (double)Math.Max(1, rec.Deaths);
                var minutes = rec.Duration / 60.0;
                foreach (var g in egg.Goals.Where(g => !g.Done))
                {
                    var n = g.N ?? 0;
                    switch (g.Type)
                    {
                        case "wins":
                            if (rec.Win)
                            {
                                g.Progress++;
                            }

                            break;
                        case "streak":
                            g.Progress = rec.Win ? g.Progress + 1 : 0;
                            break;
                        case "diff":
                            if (rec.Win && !g.Seen.Contains(rec.ChampionKey))
                            {
                                g.Seen.Add(rec.ChampionKey);
                                g.Progress = g.Seen.Count;
                            }

                            break;
                        case "kills":
                            g.Progress = rec.Win && rec.Kills >= n ? 1 : g.Progress;
                            break;
                        case "deathless":
                            g.Progress = rec.Win && rec.Deaths == 0 ? 1 : g.Progress;
                            break;
                        case "kda":
                            g.Progress = rec.Win && kda >= n ? 1 : g.Progress;
                            break;
                        case "vision":
                            g.Progress = rec.Win && rec.Vision >= n ? 1 : g.Progress;
                            break;
                        case "damage":
                            g.Progress = rec.Win && rec.Damage >= n ? 1 : g.Progress;
                            break;
                        case "fast":
                            g.Progress = rec.Win && minutes > 0 && minutes < n ? 1 : g.Progress;
                            break;
                        case "cs":
                            g.Progress = rec.Win && minutes > 0 && rec.Cs / minutes >= n ? 1 : g.Progress;
                            break;
                        case "item":
                            g.Progress = rec.Win && g.Item is not null && rec.Items.Contains(g.Item.Value) ? 1 : g.Progress;
                            break;
                        case "parent_win":
                            g.Progress = rec.Win && g.Keys.Contains(rec.ChampionKey) ? 1 : g.Progress;
                            break;
                        case "parent_kills":
                            g.Progress = rec.Win && g.Keys.Contains(rec.ChampionKey) && rec.Kills >= n ? 1 : g.Progress;
                            break;
                        case "parent_kda":
                            g.Progress = rec.Win && g.Keys.Contains(rec.ChampionKey) && kda >= n ? 1 : g.Progress;
                            break;
                        case "region_win":
                            if (rec.Win && g.Keys.Contains(rec.ChampionKey))
                            {
                                g.Progress++;
                            }

                            break;
                        case "role_win":
                            if (rec.Win && g.Position is not null && rec.Position == g.Position)
                            {
                                g.Progress++;
                            }

                            break;
                        case "duo":
                            if (rec.Win && g.Keys.Contains(rec.ChampionKey) && !g.Seen.Contains(rec.ChampionKey))
                            {
                                g.Seen.Add(rec.ChampionKey);
                                g.Progress = g.Seen.Count;
                            }

                            break;
                    }

                    if (g.Progress >= g.Target)
                    {
                        g.Done = true;
                        Log(run, "egg", $"{egg.Name} : objectif rempli ({g.Label})", ctx.Now, rec.No);
                    }
                }

                if (egg.Goals.All(g => g.Done))
                {
                    Hatch(run, egg, ctx, toasts, rec.No);
                }
            }
        }

        private static void Hatch(PokelolRunState run, PokelolEgg egg, PokelolContext ctx, List<PokelolToast> toasts, int gameNo)
        {
            // A fusion egg hatches from its pool, minus whoever joined the run since; from any champion without one.
            var owned = run.Champions.Select(c => c.Key).ToHashSet();
            var pool = egg.Pool.Count > 0
                ? egg.Pool.Where(k => !owned.Contains(k)).Select(ctx.Catalog.ChampionByKey).OfType<DataDragonChampion>().ToList()
                : FreshPool(run, ctx.Catalog);
            if (pool.Count == 0 && run.Version >= RulesV6)
            {
                pool = FreshPool(run, ctx.Catalog);
            }

            egg.Status = "hatched";
            egg.HatchedOn = ctx.Now;
            if (pool.Count == 0)
            {
                run.Gold += 300;
                Log(run, "egg", $"{egg.Name} éclos… vide : tous ses champions possibles sont déjà dans la run (+300 or)", ctx.Now);
                return;
            }

            var meta = pool[ctx.Rng.Next(pool.Count)];
            var shiny = ShinyRoll(run.Rules, ctx.Rng.NextDouble());
            var skin = NewSkin(run, meta, shiny, ctx);
            var ch = MakeChampion(
                run,
                new PokelolStarterOption
                {
                    ChampionId = meta.Id,
                    Key = meta.Key,
                    Name = meta.Name,
                    Title = meta.Title,
                    SkinNum = skin.Num,
                    SkinName = skin.Name,
                    SkinPending = skin.Pending,
                    Build = PokelolArchetypes.ChampionBuild(meta, ctx.Rng.NextDouble),
                    Shiny = shiny,
                },
                "egg",
                null,
                ctx.Now,
                gameNo);
            var dest = Place(run, ch);
            egg.ResultUid = ch.Uid;
            Log(run, "hatch", $"{egg.Name} éclos : {ch.Name}{(shiny ? " ✦ SHINY" : string.Empty)} ({(dest == "team" ? "dans l’équipe" : "au PC")})", ctx.Now, gameNo, ch.Uid);
            toasts.Add(Toast("drop", $"{(shiny ? "✦ SHINY ! " : string.Empty)}{egg.Name} éclos !", $"{ch.Name} {(dest == "team" ? "rejoint l’équipe" : "est rangé·e au PC")}", ch.ChampionId, ch.Uid, shiny));
        }
    }
}
