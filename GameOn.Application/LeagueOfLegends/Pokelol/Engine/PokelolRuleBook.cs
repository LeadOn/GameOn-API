// <copyright file="PokelolRuleBook.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <summary>
    /// The PokeLoL rules ("V2"): defaults, shop, level perks, streak bonuses, eggs, modes and affinity helpers.
    /// </summary>
    public static class PokelolRuleBook
    {
        /// <summary>
        /// Points of a normal game at a flat rate.
        /// </summary>
        public const int NormalFlat = 15;

        /// <summary>
        /// The shop.
        /// </summary>
        public static readonly IReadOnlyList<PokelolShopItem> ShopItems = new List<PokelolShopItem>
        {
            new PokelolShopItem { Id = "revive", Name = "Rappel", Price = 2000, Description = "Ramène un champion mort au combat. Il revient au PC, niveau conservé.", Target = "dead" },
            new PokelolShopItem { Id = "treat", Name = "Friandise", Price = 150, Description = "Un champion de l’équipe n’est plus triste : affinité à 2, oubli remis à zéro.", Target = "team" },
            new PokelolShopItem { Id = "bond", Name = "Lien d’amitié", Price = 350, Description = "Un champion de l’équipe gagne 3 d’affinité (sans aller jusqu’au repos), oubli remis à zéro.", Target = "team" },
            new PokelolShopItem { Id = "obey", Name = "Potion de calme", Price = 200, Description = "Un champion au repos (affinité au maximum) se remet sur pied : il peut rejouer tout de suite.", Target = "team" },
            new PokelolShopItem { Id = "teamTicket", Name = "Ticket d’équipe", Price = 250, Description = "+1 changement d’équipe (sinon, 1 toutes les 10 games).", Instant = true },
            new PokelolShopItem { Id = "reroll", Name = "Relance de roue", Price = 300, Description = "Relance une roue de capture déjà tournée, avant de valider." },
            new PokelolShopItem { Id = "slot", Name = "Place en plus", Price = 1200, Description = "Ajoute une place dans l’équipe (jusqu’à 8).", Instant = true, Max = 2 },
            new PokelolShopItem { Id = "egg_common", Name = "Œuf mystère", Price = 300, Description = "Deux de tes champions tirés au sort fusionnent : il en sortira un champion du poste ou de la région de l’un d’eux.", Instant = true, Egg = "common", ChosenParents = 0 },
            new PokelolShopItem { Id = "egg_rare", Name = "Œuf croisé", Price = 700, Description = "Tu choisis un parent, l’autre est tiré au sort parmi tes champions.", Instant = true, Egg = "rare", ChosenParents = 1 },
            new PokelolShopItem { Id = "egg_legend", Name = "Œuf sur mesure", Price = 1500, Description = "Tu choisis les deux parents.", Instant = true, Egg = "legend", ChosenParents = 2 },
        };

        /// <summary>
        /// What each level unlocks.
        /// </summary>
        public static readonly IReadOnlyDictionary<int, string> LevelPerks = new Dictionary<int, string>
        {
            [1] = "Tout est imposé : objets, page de runes et sorts d’invocateur",
            [2] = "Changer de rune majeure (1 fois) · 1 objet en plus",
            [3] = "Une 2e rune majeure · 2 objets en plus · 1 sort d’invocateur en plus",
            [4] = "3 objets en plus",
            [5] = "Changer son build, pas ses runes (1 fois) · 4 objets en plus · 1 sort d’invocateur en plus",
            [6] = "5 objets en plus",
            [7] = "6 objets en plus",
            [8] = "Un 2e build · 7 objets en plus · 1 sort d’invocateur en plus",
            [9] = "8 objets en plus",
            [10] = "Évolution : un skin à choisir parmi les tiens et une 2e vie · 9 objets en plus",
        };

        /// <summary>
        /// Summoner's Rift summoner spells, by ID, with their French names.
        /// </summary>
        public static readonly IReadOnlyDictionary<int, string> RiftSpells = new Dictionary<int, string>
        {
            [4] = "Saut éclair", [14] = "Embrasement", [12] = "Téléportation", [11] = "Châtiment", [7] = "Soins",
            [6] = "Fantôme", [21] = "Barrière", [3] = "Fatigue", [1] = "Purge",
        };

        /// <summary>
        /// Summoner's Rift queues, by ID, in French (to flag a game played in the wrong one).
        /// </summary>
        public static readonly IReadOnlyDictionary<int, string> QueueFr = new Dictionary<int, string>
        {
            [400] = "Normale (draft)", [420] = "Classée Solo/Duo", [430] = "Normale (aveugle)", [440] = "Classée Flex", [480] = "Swiftplay", [490] = "Normale (partie rapide)",
        };

        private static readonly Dictionary<string, string> PositionFr = new Dictionary<string, string>
        {
            ["TOP"] = "Top", ["JUNGLE"] = "Jungle", ["MID"] = "Mid", ["ADC"] = "ADC", ["SUPPORT"] = "Support",
        };

        private static readonly Dictionary<string, string> RiotPositions = new Dictionary<string, string>
        {
            ["TOP"] = "TOP", ["JUNGLE"] = "JUNGLE", ["MID"] = "MIDDLE", ["ADC"] = "BOTTOM", ["SUPPORT"] = "UTILITY",
        };

        // The objectives a game may carry: a threshold and the shop gold it pays, harder thresholds pay more.
        private static readonly IReadOnlyList<(string Type, (double N, int Gold)[] Options)> Objectives = new List<(string Type, (double N, int Gold)[] Options)>
        {
            ("kills", new[] { (8.0, 150), (10.0, 200) }),
            ("deathless", new[] { (0.0, 200) }),
            ("kda", new[] { (4.0, 150), (6.0, 200) }),
            ("soul", new[] { (4.0, 150) }),
            ("baron", new[] { (1.0, 100) }),
            ("firstBlood", new[] { (1.0, 100) }),
            ("vision", new[] { (30.0, 100), (45.0, 150) }),
            ("cs", new[] { (7.0, 150), (8.0, 200) }),
            ("damage", new[] { (25000.0, 150), (35000.0, 200) }),
            ("fast", new[] { (25.0, 150) }),
            ("kp", new[] { (60.0, 100), (70.0, 150) }),
        };

        /// <summary>
        /// The default rules, prices included.
        /// </summary>
        /// <returns>A fresh copy.</returns>
        public static PokelolRules DefaultRules()
        {
            var rules = new PokelolRules();
            foreach (var item in ShopItems)
            {
                rules.Prices[item.Id] = item.Price;
            }

            return rules;
        }

        /// <summary>
        /// Brings rules within their bounds, fills missing prices and sets the queues from the mode.
        /// </summary>
        /// <param name="rules">Rules as sent.</param>
        /// <param name="mode">Run mode.</param>
        /// <returns>The same rules, cleaned.</returns>
        public static PokelolRules Sanitize(PokelolRules? rules, string mode)
        {
            var r = rules ?? DefaultRules();
            static int Clamp(int v, int lo, int hi) => Math.Max(lo, Math.Min(hi, v));
            r.PlacementGames = Clamp(r.PlacementGames, 0, 30);
            r.RoundEveryWins = Clamp(r.RoundEveryWins, 1, 10);
            r.RoundEveryLP = Clamp(r.RoundEveryLP, 10, 1000);
            r.CaptureLoss = r.CaptureLoss == "retry" ? "retry" : "lost";
            r.KillDropChance = Math.Max(0, Math.Min(100, r.KillDropChance));
            r.ShinyOdds = Clamp(r.ShinyOdds, 0, 100000);
            r.TeamSize = Clamp(r.TeamSize, 1, 10);
            r.TeamChangeEvery = Clamp(r.TeamChangeEvery, 1, 50);
            r.MaxLevel = Clamp(r.MaxLevel, 1, 10);
            r.ObedienceLimit = Clamp(r.ObedienceLimit, 0, 30);
            r.RestGames = Clamp(r.RestGames, 0, 10);
            r.AffinityStart = Clamp(r.AffinityStart, 0, 10);
            r.AffinityShiny = Clamp(r.AffinityShiny, 0, 10);
            r.NeglectAfter = Clamp(r.NeglectAfter, 0, 50);
            r.LeaveAfter = Clamp(r.LeaveAfter, 0, 50);
            r.PcLeaveAfter = Clamp(r.PcLeaveAfter, 0, 100);
            r.LeaveChance = Clamp(r.LeaveChance, 0, 100);
            r.BuildPenalty = r.BuildPenalty == "none" ? "none" : "noReward";
            r.MaxEggs = Clamp(r.MaxEggs, 1, 6);
            r.EggCooldown = Clamp(r.EggCooldown, 0, 50);
            r.MvpGold = Clamp(r.MvpGold, 0, 1000);
            r.DoubleXpChance = Clamp(r.DoubleXpChance, 0, 100);
            r.NormalPoints = r.NormalPoints == "flat" ? "flat" : "mmr";
            r.WinGold = Clamp(r.WinGold, 0, 5000);
            r.LossGold = Clamp(r.LossGold, 0, 5000);
            r.KillGold = Clamp(r.KillGold, 0, 1000);
            r.Prices ??= new Dictionary<string, int>();
            foreach (var item in ShopItems)
            {
                r.Prices[item.Id] = r.Prices.TryGetValue(item.Id, out var price) ? Clamp(price, 0, 100000) : item.Price;
            }

            foreach (var unknown in r.Prices.Keys.Where(k => ShopItems.All(i => i.Id != k)).ToList())
            {
                r.Prices.Remove(unknown);
            }

            r.Queues = ModeQueues(mode).ToList();
            return r;
        }

        /// <summary>
        /// Normalises a mode name.
        /// </summary>
        /// <param name="mode">Mode as sent.</param>
        /// <returns>solo, flex or normal.</returns>
        public static string NormMode(string? mode) => mode is "flex" or "normal" ? mode : "solo";

        /// <summary>
        /// The queues a mode counts.
        /// </summary>
        /// <param name="mode">Mode.</param>
        /// <returns>Queue IDs.</returns>
        public static IReadOnlyList<int> ModeQueues(string mode) => NormMode(mode) switch
        {
            "flex" => new[] { 440 },
            "normal" => new[] { 400, 430, 480, 490 },
            _ => new[] { 420 },
        };

        /// <summary>
        /// The ranked queue a mode follows the LP of, or null for normal games.
        /// </summary>
        /// <param name="mode">Mode.</param>
        /// <returns>The queue ID.</returns>
        public static int? RankedQueue(string mode) => NormMode(mode) switch
        {
            "flex" => 440,
            "normal" => null,
            _ => 420,
        };

        /// <summary>
        /// The league-v4 queue type of a mode, or null for normal games.
        /// </summary>
        /// <param name="mode">Mode.</param>
        /// <returns>RANKED_SOLO_5x5, RANKED_FLEX_SR or null.</returns>
        public static string? RankedQueueType(string mode) => NormMode(mode) switch
        {
            "flex" => "RANKED_FLEX_SR",
            "normal" => null,
            _ => "RANKED_SOLO_5x5",
        };

        /// <summary>
        /// The French label of a mode.
        /// </summary>
        /// <param name="mode">Mode.</param>
        /// <returns>The label.</returns>
        public static string ModeLabel(string mode) => NormMode(mode) switch
        {
            "flex" => "Classée Flex",
            "normal" => "Normale",
            _ => "Classée Solo/Duo",
        };

        /// <summary>
        /// Virtual points of a normal game: the further the simulated MMR is above the points, the more a win
        /// earns and the less a loss costs, as in ranked.
        /// </summary>
        /// <param name="points">Current points.</param>
        /// <param name="mmr">Simulated MMR.</param>
        /// <param name="win">Whether the game was won.</param>
        /// <returns>Points won (positive) or lost (negative).</returns>
        public static int NormalPoints(int points, int? mmr, bool win)
        {
            var gap = (mmr ?? points) - points;
            static int Clamp(double v, int lo, int hi) => Math.Max(lo, Math.Min(hi, (int)Math.Round(v, MidpointRounding.AwayFromZero)));
            return win ? Clamp(20 + (gap / 25.0), 12, 35) : -Clamp(20 - (gap / 25.0), 10, 30);
        }

        /// <summary>
        /// The step the simulated MMR moves by after a game, faster on a streak.
        /// </summary>
        /// <param name="sameStreak">Games in a row with the same result before this one.</param>
        /// <returns>The step.</returns>
        public static int MmrStep(int sameStreak) => Math.Min(38, 22 + (4 * sameStreak));

        /// <summary>
        /// Extra items allowed at a level (level 2: 1 ... level 10: 9).
        /// </summary>
        /// <param name="level">Level.</param>
        /// <returns>The number of extra item slots.</returns>
        public static int ExtraSlotsAt(int level) => Math.Max(0, Math.Min(9, level - 1));

        /// <summary>
        /// Extra summoner spells allowed at a level: one at level 3, one more at 5 and at 8.
        /// </summary>
        /// <param name="level">Level.</param>
        /// <returns>The number of extra spell slots.</returns>
        public static int SpellSlotsAt(int level) => (level >= 3 ? 1 : 0) + (level >= 5 ? 1 : 0) + (level >= 8 ? 1 : 0);

        /// <summary>
        /// The French name of a summoner spell.
        /// </summary>
        /// <param name="id">Spell ID.</param>
        /// <returns>Its name, or "sort {id}".</returns>
        public static string SpellName(int id) => RiftSpells.TryGetValue(id, out var name) ? name : $"sort {id}";

        /// <summary>
        /// The affinity at which a champion turns capricious.
        /// </summary>
        /// <param name="rules">Rules.</param>
        /// <param name="champion">Champion (kept for callers; the limit no longer depends on it).</param>
        /// <returns>The limit, 0 when it is off.</returns>
        public static int ObedienceLimitOf(PokelolRules rules, PokelolChampion? champion)
            => rules.ObedienceLimit > 0 ? rules.ObedienceLimit : 0;

        /// <summary>
        /// Whether a champion rests: its affinity reached the limit, so it cannot be played until the games of its
        /// rest are done (never a shiny). A game played with it does not count.
        /// </summary>
        /// <param name="champion">Champion.</param>
        /// <returns>True when resting.</returns>
        public static bool IsResting(PokelolChampion? champion)
            => champion is not null && !champion.Shiny && champion.Status == "alive" && champion.RestLeft > 0;

        /// <summary>
        /// Whether a resting champion cannot be played: only while another champion of the team can. When nobody
        /// else can (a lone champion, or every other one resting too), it plays and the game counts — otherwise no
        /// game would count any more, and a rest only ends on games that count.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="champion">Champion.</param>
        /// <returns>True when a game played with it does not count.</returns>
        public static bool BlockedByRest(PokelolRunState run, PokelolChampion? champion)
            => IsResting(champion) && HasOtherPlayable(run, champion!);

        /// <summary>
        /// Whether the team has another living champion that is not resting.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="champion">Champion left aside.</param>
        /// <returns>True when someone else can be played.</returns>
        public static bool HasOtherPlayable(PokelolRunState run, PokelolChampion champion)
            => PokelolEngine.TeamChamps(run).Any(c => c.Uid != champion.Uid && c.Status == "alive" && !IsResting(c));

        /// <summary>
        /// Draws what a game that is not a capture game is worth: rarely double experience, otherwise an
        /// objective paying shop gold.
        /// </summary>
        /// <param name="rules">Rules.</param>
        /// <param name="rng">Random source in [0, 1).</param>
        /// <returns>The event.</returns>
        public static PokelolGameEvent DrawEvent(PokelolRules rules, Func<double> rng)
        {
            if (rng() * 100 < rules.DoubleXpChance)
            {
                return new PokelolGameEvent { Kind = "doubleXp", Label = "Double XP : une victoire vaut deux niveaux" };
            }

            var (type, options) = Objectives[Math.Min(Objectives.Count - 1, (int)Math.Floor(rng() * Objectives.Count))];
            var (n, gold) = options[Math.Min(options.Length - 1, (int)Math.Floor(rng() * options.Length))];
            var ev = new PokelolGameEvent { Kind = "objective", Type = type, N = n, Gold = gold };
            ev.Label = ObjectiveLabel(ev);
            return ev;
        }

        /// <summary>
        /// The capture game's event.
        /// </summary>
        /// <returns>The event.</returns>
        public static PokelolGameEvent CaptureEvent() => new PokelolGameEvent { Kind = "capture", Label = "Game de capture : gagne-la et une roue s’ouvre" };

        /// <summary>
        /// The French label of a game objective.
        /// </summary>
        /// <param name="ev">Objective.</param>
        /// <returns>The label.</returns>
        public static string ObjectiveLabel(PokelolGameEvent ev)
        {
            var n = ev.N ?? 0;
            return ev.Type switch
            {
                "kills" => $"Gagne avec {n} kills ou plus",
                "deathless" => "Gagne sans mourir",
                "kda" => $"Gagne avec un KDA de {n} ou plus",
                "soul" => "Gagne avec l’âme du dragon pour ton équipe",
                "baron" => "Gagne en prenant au moins un Baron",
                "firstBlood" => "Gagne avec le first blood pour ton équipe",
                "vision" => $"Gagne avec {n} de score de vision ou plus",
                "cs" => $"Gagne avec {n} CS par minute ou plus",
                "damage" => $"Gagne avec {Math.Round(n / 1000)}k dégâts aux champions ou plus",
                "fast" => $"Gagne en moins de {n} minutes",
                "kp" => $"Gagne avec {n} % de participation aux kills ou plus",
                _ => ev.Type ?? string.Empty,
            };
        }

        /// <summary>
        /// Whether a game met its objective. Every objective needs the win.
        /// </summary>
        /// <param name="ev">Objective.</param>
        /// <param name="rec">The game as recorded.</param>
        /// <param name="g">The game as read.</param>
        /// <returns>True when met.</returns>
        public static bool ObjectiveMet(PokelolGameEvent ev, PokelolGameRecord rec, PokelolNormalizedGame g)
        {
            if (!rec.Win)
            {
                return false;
            }

            var n = ev.N ?? 0;
            var minutes = Math.Max(1, rec.Duration / 60.0);
            return ev.Type switch
            {
                "kills" => rec.Kills >= n,
                "deathless" => rec.Deaths == 0,
                "kda" => (rec.Kills + rec.Assists) / (double)Math.Max(1, rec.Deaths) >= n,
                "soul" => g.TeamDragons >= 4,
                "baron" => g.TeamBarons >= 1,
                "firstBlood" => g.TeamFirstBlood,
                "vision" => rec.Vision >= n,
                "cs" => rec.Cs / minutes >= n,
                "damage" => rec.Damage >= n,
                "fast" => minutes < n,
                "kp" => g.Me.KillParticipation >= n,
                _ => false,
            };
        }

        /// <summary>
        /// Why a team champion may leave and what to do. The neglect counter only runs at 0 affinity; nothing
        /// moves on the PC; a shiny never leaves.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="champion">Champion.</param>
        /// <returns>The risks, empty when there are none.</returns>
        public static List<PokelolLeaveRisk> LeaveRisks(PokelolRunState run, PokelolChampion champion)
        {
            var risks = new List<PokelolLeaveRisk>();
            var r = run.Rules;
            if (champion.Status == "alive" && !champion.Shiny && run.Pc.Contains(champion.Uid))
            {
                // On the PC: after N games without being played, it leaves at the next one.
                var pcLeft = r.PcLeaveAfter - champion.PcIdle;
                if (r.PcLeaveAfter > 0 && pcLeft <= 5)
                {
                    risks.Add(new PokelolLeaveRisk
                    {
                        Kind = "pc",
                        Level = pcLeft <= 1 ? "critical" : "warn",
                        Short = pcLeft <= 0 ? "PART À LA PROCHAINE GAME" : $"PART DANS {pcLeft + 1} GAMES",
                        Reason = $"Pas joué depuis {champion.PcIdle} games. Au bout de {r.PcLeaveAfter} games sans être joué, il quitte le PC à la suivante.",
                        Fix = "Mets-le dans l’équipe et joue-le.",
                    });
                }

                return risks;
            }

            if (champion.Status != "alive" || champion.Shiny || !run.Team.Contains(champion.Uid) || champion.Affinity > 0)
            {
                return risks;
            }

            var idle = champion.Idle;
            const string Fix = "Joue-le à la prochaine game (affinité +1) ou donne-lui une friandise. Au PC, il ne risque rien.";
            if (r.LeaveChance >= 100 && r.NeglectAfter > 0 && idle >= r.NeglectAfter)
            {
                // Sad, counted out of LeaveAfter: at the end of it, it leaves for sure.
                var left = r.LeaveAfter > 0 ? r.LeaveAfter - idle : 0;
                risks.Add(new PokelolLeaveRisk
                {
                    Kind = "sad",
                    Level = left <= 2 ? "critical" : "warn",
                    Short = r.LeaveAfter > 0 ? $"TRISTE {idle}/{r.LeaveAfter}" : "TRISTE",
                    Reason = left > 0
                        ? $"À 0 d’affinité depuis {idle} games. À {r.LeaveAfter}, il part pour de bon : encore {left} game{(left > 1 ? "s" : string.Empty)} sans lui."
                        : $"À 0 d’affinité depuis {idle} games.",
                    Fix = Fix,
                });
            }
            else if (r.LeaveAfter > 0 && idle >= r.LeaveAfter)
            {
                risks.Add(new PokelolLeaveRisk
                {
                    Kind = "leave",
                    Level = "critical",
                    Short = $"{r.LeaveChance} % DE DÉPART / GAME",
                    Reason = $"À 0 d’affinité depuis {idle} games : à chaque game sans lui, il a {r.LeaveChance} % de risque de partir.",
                    Fix = Fix,
                });
            }
            else if (r.NeglectAfter > 0 && idle >= r.NeglectAfter)
            {
                var left = r.LeaveAfter > 0 ? r.LeaveAfter - idle : 0;
                var more = left > 0 ? $" Encore {left} game{(left > 1 ? "s" : string.Empty)} sans lui et il risque de partir ({r.LeaveChance} % par game)." : string.Empty;
                risks.Add(new PokelolLeaveRisk
                {
                    Kind = "sad",
                    Level = "warn",
                    Short = "TRISTE",
                    Reason = $"À 0 d’affinité depuis {idle} games.{more}",
                    Fix = Fix,
                });
            }

            return risks;
        }

        /// <summary>
        /// The bonus a win streak earns, if any.
        /// </summary>
        /// <param name="streak">Streak length.</param>
        /// <returns>Gold, team changes, egg rarity and text, or null.</returns>
        public static (int Gold, int TeamChanges, string? Egg, string Text)? StreakBonus(int streak) => streak switch
        {
            3 => (50, 0, null, "+50 or"),
            5 => (100, 1, null, "+100 or et 1 changement d’équipe"),
            7 => (0, 0, "egg_common", "un bon pour un œuf mystère"),
            10 => (0, 0, "egg_rare", "un bon pour un œuf croisé"),
            _ => null,
        };

        /// <summary>
        /// The French name of an OP.GG position.
        /// </summary>
        /// <param name="position">TOP, JUNGLE, MID, ADC or SUPPORT.</param>
        /// <returns>Top, Jungle, Mid, ADC or Support; the input when unknown.</returns>
        public static string PositionLabel(string position) => PositionFr.TryGetValue(position, out var label) ? label : position;

        /// <summary>
        /// An OP.GG position as Riot spells it in a match (`teamPosition`).
        /// </summary>
        /// <param name="position">TOP, JUNGLE, MID, ADC or SUPPORT.</param>
        /// <returns>TOP, JUNGLE, MIDDLE, BOTTOM or UTILITY; null when unknown.</returns>
        public static string? RiotPosition(string? position) => position is not null && RiotPositions.TryGetValue(position, out var riot) ? riot : null;

        /// <summary>
        /// The French label of an egg goal.
        /// </summary>
        /// <param name="goal">Goal.</param>
        /// <returns>The label.</returns>
        public static string EggGoalLabel(PokelolEggGoal goal) => goal.Type switch
        {
            "wins" => $"Gagne {goal.N} games",
            "streak" => $"Gagne {goal.N} games d’affilée",
            "kills" => $"Gagne une game avec {goal.N} kills ou plus",
            "deathless" => "Gagne une game sans mourir",
            "kda" => $"Gagne une game avec un KDA de {goal.N} ou plus",
            "vision" => $"Gagne une game avec {goal.N} de score de vision ou plus",
            "damage" => $"Gagne une game avec {Math.Round((goal.N ?? 0) / 1000)}k dégâts aux champions",
            "fast" => $"Gagne une game en moins de {goal.N} minutes",
            "cs" => $"Gagne une game avec {goal.N} CS par minute ou plus",
            "diff" => $"Gagne avec {goal.N} champions différents",
            "item" => $"Gagne une game en finissant {goal.ItemName ?? "l’objet imposé"}",
            "parent_win" => $"Gagne une game avec {goal.Subject}",
            "parent_kills" => $"Gagne une game avec {goal.Subject} et {goal.N} kills ou plus",
            "parent_kda" => $"Gagne une game avec {goal.Subject} et un KDA de {goal.N} ou plus",
            "region_win" => goal.Target > 1 ? $"Gagne {goal.Target} games avec des champions de {goal.Subject}" : $"Gagne une game avec un champion de {goal.Subject}",
            "role_win" => goal.Target > 1 ? $"Gagne {goal.Target} games au poste {goal.Subject}" : $"Gagne une game au poste {goal.Subject}",
            "duo" => $"Gagne une game avec chacun : {goal.Subject}",
            _ => goal.Type,
        };
    }
}
