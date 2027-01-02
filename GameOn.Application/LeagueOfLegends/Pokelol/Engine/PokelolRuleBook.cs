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
        /// The highest level a champion reaches under any rules (<see cref="PokelolRules.MaxLevel"/> is clamped to it).
        /// </summary>
        public const int TopLevel = 100;

        /// <summary>
        /// The revision of the defaults <see cref="FillNewRules"/> brings saved rules to (<see cref="PokelolRules.Revision"/>).
        /// </summary>
        public const int RulesRevision = 11;

        /// <summary>
        /// The health points a potion gives back.
        /// </summary>
        public const int PotionHp = 30;

        /// <summary>
        /// The health points a full restore gives back, with a cure of any status.
        /// </summary>
        public const int FullRestoreHp = 40;

        /// <summary>
        /// The chance, in percent, that a death is dodged under the fog.
        /// </summary>
        public const int FogDodgeChance = 10;

        /// <summary>
        /// The chance, in percent, that a death is a critical hit in a storm.
        /// </summary>
        public const int StormCriticalChance = 15;

        /// <summary>
        /// The chance, in percent, that a death freezes the champion under the snow, whoever killed it.
        /// </summary>
        public const int SnowFreezeChance = 5;

        /// <summary>
        /// The shop.
        /// </summary>
        public static readonly IReadOnlyList<PokelolShopItem> ShopItems = new List<PokelolShopItem>
        {
            new PokelolShopItem { Id = "potion", Category = "care", Name = "Potion", Price = 100, Description = $"Rend {PotionHp} PV à un champion, dans l’équipe comme au PC.", Target = "alive", MinVersion = PokelolEngine.RulesV6 },
            new PokelolShopItem { Id = "fullRestore", Category = "care", Name = "Guérison", Price = 250, Description = $"Rend {FullRestoreHp} PV à un champion et soigne son statut, quel qu’il soit : poison, brûlure ou gel.", Target = "alive", MinVersion = PokelolEngine.RulesV6 },
            new PokelolShopItem { Id = "antidote", Category = "care", Name = "Antidote", Price = 50, Description = "Soigne un champion empoisonné.", Target = "alive", MinVersion = PokelolEngine.RulesV6 },
            new PokelolShopItem { Id = "burnHeal", Category = "care", Name = "Anti-brûle", Price = 50, Description = "Soigne un champion brûlé.", Target = "alive", MinVersion = PokelolEngine.RulesV6 },
            new PokelolShopItem { Id = "iceHeal", Category = "care", Name = "Antigel", Price = 50, Description = "Dégèle un champion : il peut jouer dès la prochaine game.", Target = "alive", MinVersion = PokelolEngine.RulesV6 },
            new PokelolShopItem { Id = "revive", Category = "care", Name = "Rappel", Price = 750, Description = "Le seul moyen de ramener un champion mort au combat. Il garde son niveau et revient au PC sans affinité, avec la moitié de ses PV.", Target = "dead" },
            new PokelolShopItem { Id = "candy", Category = "team", Name = "Super Bonbon", Price = 150, Description = "Un champion gagne un niveau, dans l’équipe comme au PC, avec tout ce qu’il débloque.", Target = "level", MinVersion = PokelolEngine.RulesV6 },
            new PokelolShopItem { Id = "treat", Category = "bond", Name = "Friandise", Price = 75, Description = "Un champion de l’équipe n’est plus triste : affinité à 2, oubli remis à zéro.", Target = "team" },
            new PokelolShopItem { Id = "bond", Category = "bond", Name = "Lien d’amitié", Price = 150, Description = "Un champion de l’équipe gagne 3 d’affinité (sans aller jusqu’au repos), oubli remis à zéro.", Target = "team" },
            new PokelolShopItem { Id = "obey", Category = "bond", Name = "Potion de calme", Price = 100, Description = "Un champion au repos (affinité au maximum) se remet sur pied : il peut rejouer tout de suite.", Target = "team" },
            new PokelolShopItem { Id = "teamTicket", Category = "team", Name = "Ticket d’équipe", Price = 200, Description = "+1 changement d’équipe, sans attendre que le PC s’ouvre. À utiliser avant ta prochaine game.", Instant = true },
            new PokelolShopItem { Id = "reroll", Category = "capture", Name = "Relance de roue", Price = 150, Description = "Relance une roue de capture déjà tournée, avant de valider." },
            new PokelolShopItem { Id = "egg_common", Category = "capture", Name = "Œuf mystère", Price = 400, Description = "Deux de tes champions tirés au sort fusionnent : il en sortira un champion du poste ou de la région de l’un d’eux.", Instant = true, Egg = "common", ChosenParents = 0 },
            new PokelolShopItem { Id = "egg_rare", Category = "capture", Name = "Œuf croisé", Price = 700, Description = "Tu choisis un parent, l’autre est tiré au sort parmi tes champions.", Instant = true, Egg = "rare", ChosenParents = 1 },
            new PokelolShopItem { Id = "egg_legend", Category = "capture", Name = "Œuf sur mesure", Price = 1000, Description = "Tu choisis les deux parents.", Instant = true, Egg = "legend", ChosenParents = 2 },
        };

        /// <summary>
        /// The items only a chest may hold (rules version 5), with the weight of each, never sold. See <see cref="LootOf"/>.
        /// </summary>
        public static readonly IReadOnlyList<(PokelolShopItem Item, int Weight)> Loot = new List<(PokelolShopItem Item, int Weight)>
        {
            (new PokelolShopItem { Id = "drink", Category = "bond", Name = "Boisson fraîche", Description = "Un champion au repos (affinité au maximum) perd un cran de fatigue : il peut rejouer tout de suite.", Target = "team", Rarity = "common" }, 30),
            (new PokelolShopItem { Id = "berry", Category = "bond", Name = "Baie du souvenir", Description = "Un champion négligé (à 0 d’affinité) oublie une game sans lui.", Target = "team", Rarity = "common" }, 30),
            (new PokelolShopItem { Id = "pcKey", Category = "team", Name = "Clé du PC", Description = "Ouvre le PC tout de suite : +1 changement d’équipe, à utiliser avant ta prochaine game.", Target = "run", Rarity = "rare" }, 18),
            (new PokelolShopItem { Id = "ball", Category = "capture", Name = "Poké Ball", Description = "Ton premier kill sur un champion que tu n’as pas dans la run le capture à coup sûr. Elle attend l’occasion.", Target = "run", Rarity = "epic" }, 12),
            (new PokelolShopItem { Id = "lure", Category = "capture", Name = "Parfum de capture", Description = "Ta prochaine game est une game de capture.", Target = "run", Rarity = "legendary" }, 10),
        };

        /// <summary>
        /// Summoner's Rift queues, by ID, in French (to flag a game played in the wrong one).
        /// </summary>
        public static readonly IReadOnlyDictionary<int, string> QueueFr = new Dictionary<int, string>
        {
            [400] = "Normale (draft)", [420] = "Classée Solo/Duo", [430] = "Normale (aveugle)", [440] = "Classée Flex", [480] = "Swiftplay", [490] = "Normale (partie rapide)",
        };

        /// <summary>
        /// The weathers (from rules version 6): their name, what they do. Each lasts 1 to 3 games; their odds are the rules' (<see cref="PokelolRules.WeatherChances"/>).
        /// </summary>
        public static readonly IReadOnlyDictionary<string, (string Name, string Effect)> Weathers = new Dictionary<string, (string, string)>
        {
            ["sun"] = ("Grand soleil", "Il dégèle ton équipe avant chaque game, et personne ne peut être gelé."),
            ["rain"] = ("Pluie", "Elle éteint les brûlures de ton équipe avant chaque game, et personne ne peut être brûlé."),
            ["fog"] = ("Brouillard", $"Joue en Remplissage (autofill). Chaque mort a {FogDodgeChance} % de chance d’être esquivée."),
            ["storm"] = ("Orage", $"Chaque mort a {StormCriticalChance} % de chance d’être un coup critique."),
            ["snow"] = ("Neige", $"Chaque mort a {SnowFreezeChance} % de chance de geler ton champion, face à n’importe quel adversaire. Personne ne peut être brûlé."),
            ["blizzard"] = ("Blizzard", "Le champion joué perd 1 PV toutes les 5 minutes de jeu."),
        };

        /// <summary>
        /// The champions who poison, burn or freeze whoever they kill (from rules version 6), by Data Dragon ID.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Ailing = new[]
        {
            (Kind: "poison", Ids: "Teemo Singed Twitch Cassiopeia KogMaw Elise Zyra Renata"),
            (Kind: "burn", Ids: "Brand Annie Smolder Rumble Shyvana Ornn Milio AurelionSol"),
            (Kind: "freeze", Ids: "Anivia Lissandra Ashe Sejuani Braum Nunu Trundle"),
        }.SelectMany(x => x.Ids.Split(' ').Select(id => (id, x.Kind))).ToDictionary(x => x.id, x => x.Kind);

        // A potion's weight in a chest, beside the items of Loot (100 in all): about one chest in three.
        private const int PotionWeight = 45;

        // The first level that gives an item, then how many levels to the next.
        private const int FirstGiftLevel = 15;
        private const int GiftStep = 5;

        // What each level unlocks, evolutions aside (LevelPerksOf).
        private static readonly IReadOnlyDictionary<int, string> LevelPerks = new Dictionary<int, string>
        {
            [1] = "Tout est imposé : objets et page de runes",
            [2] = "Changer sa page de runes (1 fois) · 1 objet en plus",
            [3] = "Une 2e page de runes (1 fois) · 2 objets en plus",
            [4] = "3 objets en plus",
            [5] = "Changer son build, pas ses runes (1 fois) · 4 objets en plus",
            [6] = "5 objets en plus",
            [7] = "6 objets en plus",
            [8] = "Un 2e build · 7 objets en plus",
            [9] = "8 objets en plus",
            [10] = "9 objets en plus",
        };

        // What a champion brings back at each of those levels, up to the revive (LevelGift).
        private static readonly string[] LevelGifts =
        {
            "potion", "fullRestore", "pcKey", "candy", "potion", "ball", "pcKey", "lure", "fullRestore",
            "ball", "pcKey", "candy", "fullRestore", "lure", "ball", "lure", "fullRestore", "revive",
        };

        // The objectives of rules version 5, met won or lost, within reach of every role: they pay a chest. `item` is there
        // twice, for the variety of its items.
        private static readonly IReadOnlyList<(string Type, double N)> LootObjectives = new List<(string Type, double N)>
        {
            ("soul", 4), ("kills", 8), ("item", 0), ("item", 0), ("deathless", 0), ("kda", 4), ("baron", 1), ("firstBlood", 1), ("kp", 60),
        };

        // The items an `item` objective asks for: situational ones, for every kind of champion. Named here since an event is
        // planned without the catalogue: check them when a season renames or removes items.
        private static readonly IReadOnlyList<(int Id, string Name)> ObjectiveItems = new List<(int Id, string Name)>
        {
            (3157, "Sablier de Zhonya"), (3026, "Ange gardien"), (3102, "Voile de la banshee"), (3814, "Manteau de la nuit"), (3075, "Cotte épineuse"),
            (3033, "Rappel mortel"), (3165, "Morellonomicon"), (3139, "Cimeterre mercuriel"), (3156, "Gueule de Malmortius"), (3143, "Présage de Randuin"),
            (4401, "Force de la nature"), (3110, "Cœur gelé"),
        };

        // The objectives a game may carry before rules version 5: a threshold and the shop gold it pays, harder thresholds pay more.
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

        private static readonly Dictionary<string, string> PositionFr = new Dictionary<string, string>
        {
            ["TOP"] = "Top", ["JUNGLE"] = "Jungle", ["MID"] = "Mid", ["ADC"] = "ADC", ["SUPPORT"] = "Support",
        };

        private static readonly Dictionary<string, string> RiotPositions = new Dictionary<string, string>
        {
            ["TOP"] = "TOP", ["JUNGLE"] = "JUNGLE", ["MID"] = "MIDDLE", ["ADC"] = "BOTTOM", ["SUPPORT"] = "UTILITY",
        };

        /// <summary>
        /// What each level unlocks, in French.
        /// </summary>
        /// <param name="version">The run's version of the rules: the evolutions moved with version 5.</param>
        /// <returns>The perks by level.</returns>
        public static Dictionary<int, string> LevelPerksOf(int version)
        {
            var perks = LevelPerks.ToDictionary(x => x.Key, x => x.Value);
            if (version >= PokelolEngine.RulesV6)
            {
                perks[5] = "Un 2e build, et ses objets en plus à rechoisir · 4 objets en plus";
                perks[8] = "Changer son build, pas ses runes (1 fois) · 7 objets en plus";
                for (var level = FirstGiftLevel; level <= TopLevel; level += GiftStep)
                {
                    perks[level] = $"Cadeau : {LevelGift(version, level)!.Name}";
                }
            }

            if (version >= PokelolEngine.RulesV5)
            {
                var hp = version >= PokelolEngine.RulesV6 ? "plus de PV, et " : string.Empty;
                perks[PokelolEngine.FirstEvolutionLevel] = $"Évolution : {hp}il prend un de tes skins · {perks[PokelolEngine.FirstEvolutionLevel]}";
                perks[PokelolEngine.LastEvolutionLevel] = $"Évolution finale : {hp}il prend un autre de tes skins · {perks[PokelolEngine.LastEvolutionLevel]}";
            }
            else
            {
                perks[PokelolEngine.LastEvolutionLevel] = $"Évolution : un skin à choisir parmi les tiens et une 2e vie · {perks[PokelolEngine.LastEvolutionLevel]}";
            }

            return perks;
        }

        /// <summary>
        /// The item a champion brings back when it reaches a level (from rules version 6).
        /// </summary>
        /// <param name="version">The run's version of the rules.</param>
        /// <param name="level">The level reached.</param>
        /// <returns>The item; null at a level that gives none.</returns>
        public static PokelolShopItem? LevelGift(int version, int level)
            => version >= PokelolEngine.RulesV6 && level is >= FirstGiftLevel and <= TopLevel && level % GiftStep == 0
                ? ShopItems.Concat(Loot.Select(x => x.Item)).First(i => i.Id == LevelGifts[(level - FirstGiftLevel) / GiftStep])
                : null;

        /// <summary>
        /// The level that unlocks a second build or the change of the first: the two swapped with rules version 6.
        /// </summary>
        /// <param name="version">The run's version of the rules.</param>
        /// <param name="second">Whether the second build is asked for.</param>
        /// <returns>The level.</returns>
        public static int BuildPerkLevel(int version, bool second) => second == version >= PokelolEngine.RulesV6 ? 5 : 8;

        /// <summary>
        /// The items a chest may hold, with the weight of each: a potion too from rules version 6.
        /// </summary>
        /// <param name="version">The run's version of the rules.</param>
        /// <returns>The items.</returns>
        public static IReadOnlyList<(PokelolShopItem Item, int Weight)> LootOf(int version)
            => version >= PokelolEngine.RulesV6 ? Loot.Prepend((ShopItems.First(i => i.Id == "potion"), PotionWeight)).ToList() : Loot;

        /// <summary>
        /// The default rules, prices included.
        /// </summary>
        /// <returns>A fresh copy.</returns>
        public static PokelolRules DefaultRules()
        {
            return FillNewRules(new PokelolRules());
        }

        /// <summary>
        /// Brings rules saved before 2026-12-12 (an admin's defaults, which carry no <see cref="PokelolRules.LeaveChances"/>)
        /// to that day's: affinity up to 3, sad from 6 games at 0 affinity, a growing chance to leave from the 7th, drops
        /// more likely on each takedown and on a support's assists, half the affinity lost for a champion the player does
        /// not own. Rules saved before 2026-12-13 (no <see cref="PokelolRules.Revision"/>) also get a new champion at 0
        /// affinity; before 2026-12-22 (revision 4), events on one game in four; before 2026-12-29 (revision 5), the gold, the
        /// prices, the shiny odds, the PC and the rest of rules version 6; before 2026-12-30, <see cref="Rebalance"/>. Only for a run
        /// about to start: a run started before keeps playing as it did, <see cref="Rebalance"/> aside. Idempotent.
        /// </summary>
        /// <param name="rules">Rules about to start a run.</param>
        /// <returns>The same rules.</returns>
        public static PokelolRules FillNewRules(PokelolRules rules)
        {
            var defaults = new PokelolRules();
            if (rules.LeaveChances is null)
            {
                rules.ObedienceLimit = defaults.ObedienceLimit;
                rules.NeglectAfter = defaults.NeglectAfter;
                rules.LeaveChances = new List<int> { 10, 20, 50 };
            }

            rules.KillDropStep ??= 1;
            rules.SupportAssistDrops ??= true;
            rules.UnownedHalfDecay ??= true;
            if ((rules.Revision ?? 0) < 6)
            {
                // Revision 4: a new champion starts at 0 affinity.
                if ((rules.Revision ?? 0) < 4)
                {
                    rules.AffinityStart = defaults.AffinityStart;
                }

                // Revision 5: events pay chests, no longer gold, and come between the captures.
                if ((rules.Revision ?? 0) < 5)
                {
                    rules.EventChance = 25;
                }

                // Revision 6: little gold (a win, one price unit: two for a potion, fifteen for a revive), shinies less rare, and a PC
                // that opens less often, and a longer rest.
                (rules.WinGold, rules.LossGold, rules.KillGold, rules.MvpGold) = (defaults.WinGold, defaults.LossGold, defaults.KillGold, defaults.MvpGold);
                rules.ShinyOdds = defaults.ShinyOdds;
                (rules.PcAccessMin, rules.PcAccessMax) = (defaults.PcAccessMin, defaults.PcAccessMax);
                rules.RestGames = defaults.RestGames;
                rules.Prices = Priced().ToDictionary(item => item.Id, item => item.Price);
            }

            Rebalance(rules);
            return rules;
        }

        /// <summary>
        /// Revisions 7 (more gold for the MVP, a dearer revive, a weather that changes more often, levels up to 100), 8 and
        /// 9 (the price of a potion), 10 (gold for a defeat) and 11 (a PC that opens more often, and is trapped more often),
        /// from 2026-12-30 on, for the runs of rules version 6 already started too. Once, so that rules edited later stay as edited.
        /// </summary>
        /// <param name="rules">Rules, changed in place.</param>
        public static void Rebalance(PokelolRules rules)
        {
            if ((rules.Revision ?? 0) >= RulesRevision)
            {
                return;
            }

            void Reprice(string id) => rules.Prices[id] = ShopItems.First(i => i.Id == id).Price;
            var defaults = new PokelolRules();
            if ((rules.Revision ?? 0) < 7)
            {
                rules.MvpGold = defaults.MvpGold;
                rules.WeatherChances = defaults.WeatherChances;
                rules.MaxLevel = defaults.MaxLevel;
                Reprice("revive");
            }

            if ((rules.Revision ?? 0) < 10)
            {
                Reprice("potion");
                rules.LossGold = defaults.LossGold;
            }

            (rules.PcAccessMin, rules.PcAccessMax, rules.PcTrapChance) = (defaults.PcAccessMin, defaults.PcAccessMax, defaults.PcTrapChance);
            rules.Revision = RulesRevision;
        }

        /// <summary>
        /// Whether a champion loses its affinity half as fast: the player does not own it in League, so cannot play it as
        /// freely (<see cref="PokelolRules.UnownedHalfDecay"/>). Never while the owned champions are unknown.
        /// </summary>
        /// <param name="rules">Rules.</param>
        /// <param name="champion">Champion.</param>
        /// <param name="ownedChampions">Keys of the champions owned, null when unknown.</param>
        /// <returns>True when it loses one point every other game.</returns>
        public static bool DecaysAtHalf(PokelolRules rules, PokelolChampion champion, ISet<string>? ownedChampions)
            => rules.UnownedHalfDecay == true && ownedChampions is not null && !ownedChampions.Contains(champion.Key);

        /// <summary>
        /// Takes one affinity point from a champion that was not played, or half of one: a champion the player does not own, or
        /// that holds the Soothe Bell, loses its point every other game. Never below 0.
        /// </summary>
        /// <param name="rules">Rules.</param>
        /// <param name="champion">Champion.</param>
        /// <param name="ownedChampions">Keys of the champions owned, null when unknown.</param>
        /// <param name="soothed">Whether it held the Soothe Bell.</param>
        public static void Decay(PokelolRules rules, PokelolChampion champion, ISet<string>? ownedChampions, bool soothed = false)
        {
            if (champion.Affinity <= 0)
            {
                champion.Affinity = 0;
                champion.HalfDecay = false;
                return;
            }

            if (DecaysAtHalf(rules, champion, ownedChampions) || soothed)
            {
                champion.HalfDecay = !champion.HalfDecay;
                if (champion.HalfDecay)
                {
                    return;
                }
            }
            else
            {
                champion.HalfDecay = false;
            }

            champion.Affinity--;
        }

        /// <summary>
        /// The chance, in percent, that the n-th takedown on a champion in a game drops it: the base chance, plus
        /// <see cref="PokelolRules.KillDropStep"/> for each takedown on it before.
        /// </summary>
        /// <param name="rules">Rules.</param>
        /// <param name="n">Takedown number on that champion, from 1.</param>
        /// <param name="factor">What the chance is multiplied by (<see cref="DropFactor"/>).</param>
        /// <returns>The chance, at most 100.</returns>
        public static double KillDropChanceAt(PokelolRules rules, int n, int factor = 1)
            => Math.Min(100, factor * (rules.KillDropChance + ((Math.Max(1, n) - 1) * Math.Max(0, rules.KillDropStep ?? 0))));

        /// <summary>
        /// What the chance of a kill drop is multiplied by with the champion played, from rules version 6: a shiny's advantage, the
        /// item it holds, and the weather its region likes or fears (0: its kills capture nobody).
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="played">Champion played.</param>
        /// <param name="launchedOn">When the game started.</param>
        /// <returns>The factor.</returns>
        public static int DropFactor(PokelolRunState run, PokelolChampion? played, DateTime launchedOn)
        {
            if (played is null || run.Version < PokelolEngine.RulesV6)
            {
                return 1;
            }

            var sky = PokelolEngine.RegionEffect(run, played, launchedOn)?.Id switch { "hunt" => 2, "lost" => 0, _ => 1 };
            return sky * (played.Shiny ? run.Rules.ShinyDropFactor : 1) * (PokelolEngine.HeldIn(played, launchedOn) == "scopeLens" ? 2 : 1);
        }

        /// <summary>
        /// Whether a champion has a shiny's former privileges: any build, and an affinity that does not count (before rules
        /// version 6).
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="shiny">Whether the champion is a shiny.</param>
        /// <returns>True when it has.</returns>
        public static bool IsPrivileged(PokelolRunState run, bool shiny) => shiny && run.Version < PokelolEngine.RulesV6;

        /// <summary>
        /// How many takedowns on one champion roll for its drop: the kills, and in a game played support the assists too
        /// (<see cref="PokelolRules.SupportAssistDrops"/>). Kills roll first, so a drop on the n-th kill stays the same
        /// whether assists count or not.
        /// </summary>
        /// <param name="rules">Rules.</param>
        /// <param name="kills">Kills on that champion.</param>
        /// <param name="assists">Assists on that champion.</param>
        /// <param name="position">The position played (`UTILITY` for support), when known.</param>
        /// <returns>The number of rolls, at most 50.</returns>
        public static int DropRolls(PokelolRules rules, int kills, int assists, string? position)
        {
            var support = rules.SupportAssistDrops == true && string.Equals(position, "UTILITY", StringComparison.OrdinalIgnoreCase);
            return Math.Min(50, Math.Max(0, kills) + (support ? Math.Max(0, assists) : 0));
        }

        /// <summary>
        /// The takedown on which luck drops a champion killed in a game: the same draw during the game (live status) and at
        /// its end.
        /// </summary>
        /// <param name="rules">Rules.</param>
        /// <param name="gameId">Riot game ID, the seed.</param>
        /// <param name="championKey">Champion killed.</param>
        /// <param name="rolls">How many takedowns roll (<see cref="DropRolls"/>).</param>
        /// <param name="factor">What the chance is multiplied by (<see cref="DropFactor"/>).</param>
        /// <returns>The takedown number, from 1; 0 without a drop.</returns>
        public static int DropHit(PokelolRules rules, string gameId, string championKey, int rolls, int factor = 1)
            => rules.KillDropChance <= 0 ? 0 : Enumerable.Range(1, Math.Max(0, rolls)).FirstOrDefault(n => PokelolRandom.KillDropRoll(gameId, championKey, n, KillDropChanceAt(rules, n, factor)));

        /// <summary>
        /// The chance, in percent, that a sad champion leaves at the game that brings it to `idle` games at 0 affinity,
        /// before <see cref="PokelolRules.LeaveAfter"/> (which ends it for sure at <see cref="PokelolRules.LeaveChance"/>
        /// 100): 0 on rules without <see cref="PokelolRules.LeaveChances"/>.
        /// </summary>
        /// <param name="rules">Rules.</param>
        /// <param name="idle">Games at 0 affinity, this one included.</param>
        /// <returns>The chance.</returns>
        public static int LeaveChanceAt(PokelolRules rules, int idle)
        {
            var chances = rules.LeaveChances;
            if (chances is null || chances.Count == 0 || rules.NeglectAfter <= 0 || idle <= rules.NeglectAfter)
            {
                return 0;
            }

            if (rules.LeaveAfter > 0 && idle >= rules.LeaveAfter)
            {
                return rules.LeaveChance;
            }

            return chances[Math.Min(chances.Count - 1, idle - rules.NeglectAfter - 1)];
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
            r.MaxLevel = Clamp(r.MaxLevel, 1, TopLevel);
            r.ObedienceLimit = Clamp(r.ObedienceLimit, 0, 30);
            r.RestGames = Clamp(r.RestGames, 0, 10);
            r.AffinityStart = Clamp(r.AffinityStart, 0, 10);
            r.AffinityShiny = Clamp(r.AffinityShiny, 0, 10);
            r.NeglectAfter = Clamp(r.NeglectAfter, 0, 50);
            r.LeaveAfter = Clamp(r.LeaveAfter, 0, 50);
            r.PcLeaveAfter = Clamp(r.PcLeaveAfter, 0, 100);
            r.LeaveChance = Clamp(r.LeaveChance, 0, 100);
            r.LeaveChances = r.LeaveChances?.Take(10).Select(c => Clamp(c, 0, 100)).ToList();
            r.KillDropStep = r.KillDropStep is null ? null : Math.Max(0, Math.Min(100, r.KillDropStep.Value));
            r.BuildPenalty = r.BuildPenalty == "none" ? "none" : "noReward";
            r.MaxEggs = Clamp(r.MaxEggs, 1, 6);
            r.EggCooldown = Clamp(r.EggCooldown, 0, 50);
            r.MvpGold = Clamp(r.MvpGold, 0, 1000);
            r.AceGold = Clamp(r.AceGold, 0, 1000);
            r.EventChance = Clamp(r.EventChance, 0, 100);
            r.DoubleXpShare = Clamp(r.DoubleXpShare, 0, 100);
            r.TradeEvery = Clamp(r.TradeEvery, 0, 50);
            r.PcAccessMin = Clamp(r.PcAccessMin, 1, 50);
            r.PcAccessMax = Clamp(r.PcAccessMax, r.PcAccessMin, 50);
            r.RocketChance = Clamp(r.RocketChance, 0, 100);
            r.ChampionHp = Clamp(r.ChampionHp, 1, 1000);
            r.EvolutionHp = Clamp(r.EvolutionHp, 0, 1000);
            r.DeathHp = Clamp(r.DeathHp, 0, 100);
            r.DefeatHpFactor = Clamp(r.DefeatHpFactor, 1, 20);
            r.AceHpFactor = Clamp(r.AceHpFactor, 1, 20);
            r.SurrenderHpFactor = Clamp(r.SurrenderHpFactor, 1, 20);
            r.DodgeChance = Clamp(r.DodgeChance, 0, 100);
            r.CriticalChance = Clamp(r.CriticalChance, 0, 100 - r.DodgeChance);
            r.AilmentChance = Clamp(r.AilmentChance, 0, 100);
            r.FreezeChance = Clamp(r.FreezeChance, 0, 100);
            r.CenterMin = Clamp(r.CenterMin, 1, 50);
            r.CenterMax = Clamp(r.CenterMax, r.CenterMin, 50);
            r.DaycareMin = Clamp(r.DaycareMin, 1, 100);
            r.DaycareMax = Clamp(r.DaycareMax, r.DaycareMin, 100);
            r.CrossroadsMin = Clamp(r.CrossroadsMin, 1, 50);
            r.CrossroadsMax = Clamp(r.CrossroadsMax, r.CrossroadsMin, 50);
            r.MerchantMin = Clamp(r.MerchantMin, 1, 100);
            r.MerchantMax = Clamp(r.MerchantMax, r.MerchantMin, 100);
            r.PcTrapChance = Clamp(r.PcTrapChance, 0, 100);
            r.ShinyDropFactor = Clamp(r.ShinyDropFactor, 1, 20);
            var chances = r.WeatherChances ?? new Dictionary<string, int>();
            r.WeatherChances = new PokelolRules().WeatherChances.ToDictionary(x => x.Key, x => Clamp(chances.GetValueOrDefault(x.Key, x.Value), 0, 100));
            r.NormalPoints = r.NormalPoints == "flat" ? "flat" : "mmr";
            r.WinGold = Clamp(r.WinGold, 0, 5000);
            r.LossGold = Clamp(r.LossGold, 0, 5000);
            r.KillGold = Clamp(r.KillGold, 0, 1000);
            r.Prices ??= new Dictionary<string, int>();
            r.Prices = Priced().ToDictionary(item => item.Id, item => Clamp(PriceOf(r, item), 0, 100000));

            r.Queues = ModeQueues(mode).ToList();
            return r;
        }

        /// <summary>
        /// The price of an item under a run's rules: the shop's, or the merchant's for an item to hold.
        /// </summary>
        /// <param name="rules">Rules.</param>
        /// <param name="item">Item.</param>
        /// <returns>The price.</returns>
        public static int PriceOf(PokelolRules rules, PokelolShopItem item) => rules.Prices.GetValueOrDefault(item.Id, item.Price);

        /// <summary>
        /// Normalises a mode name.
        /// </summary>
        /// <param name="mode">Mode as sent.</param>
        /// <returns>solo, flex or normal.</returns>
        public static string NormMode(string? mode) => mode is "flex" or "normal" ? mode : "solo";

        /// <summary>
        /// What a mode multiplies the leaderboard score by: normal games 1, Flex 1.5, Solo/Duo 2.
        /// </summary>
        /// <param name="mode">Mode.</param>
        /// <returns>The factor.</returns>
        public static double QueueFactor(string? mode) => NormMode(mode) switch
        {
            "normal" => 1,
            "flex" => 1.5,
            _ => 2,
        };

        /// <summary>
        /// What the average elo of a run multiplies the leaderboard score by: 1 in Iron, then 0.5 more per tier, 5.5 in
        /// Challenger. Absolute LP read every Master and above as Master: from there, the tiers the games ended in tell
        /// Grandmaster and Challenger apart.
        /// </summary>
        /// <param name="avgAbs">Average absolute LP after each game, or null.</param>
        /// <param name="tiers">The tier after each game.</param>
        /// <returns>The factor, 1 without an elo.</returns>
        public static double EloFactor(int? avgAbs, IEnumerable<string?> tiers)
        {
            if (avgAbs is null)
            {
                return 1;
            }

            var index = PokelolRanks.TierIndex(PokelolRanks.FromAbs(avgAbs.Value).Tier);
            if (index >= PokelolRanks.TierIndex("MASTER"))
            {
                var apex = tiers.Select(PokelolRanks.TierIndex).Where(i => i >= index).ToList();
                if (apex.Count > 0)
                {
                    index = (int)Math.Round(apex.Average(), MidpointRounding.AwayFromZero);
                }
            }

            return 1 + (0.5 * Math.Max(0, index));
        }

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
        /// Whether a queue is played in draft: a champion picked by one side is gone for the other.
        /// </summary>
        /// <param name="queueId">Queue.</param>
        /// <returns>True for a draft.</returns>
        public static bool IsDraft(int? queueId) => queueId is 400 or 420 or 440;

        /// <summary>
        /// A champion's key, as the run documents write it.
        /// </summary>
        /// <param name="championId">Riot's numeric champion ID.</param>
        /// <returns>The key.</returns>
        public static string KeyOf(int championId) => championId.ToString(System.Globalization.CultureInfo.InvariantCulture);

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
        /// The extra slots each level opens, levels 1 to <see cref="TopLevel"/>, as the meta serves them.
        /// </summary>
        /// <returns>The slots by level.</returns>
        public static Dictionary<int, PokelolLevelSlotsDto> LevelSlots()
            => Enumerable.Range(1, TopLevel).ToDictionary(level => level, level => new PokelolLevelSlotsDto { Items = ExtraSlotsAt(level) });

        /// <summary>
        /// Valid games a champion still waits before it may parent another egg; 0 when it may.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="champion">Champion.</param>
        /// <returns>The games left.</returns>
        public static int EggWait(PokelolRunState run, PokelolChampion champion) => Math.Max(0, champion.EggCooldownUntil - run.ValidGames);

        /// <summary>
        /// Whether a champion may parent an egg right now: alive, and past its last egg's wait.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="champion">Champion.</param>
        /// <returns>True when it may.</returns>
        public static bool CanParentEgg(PokelolRunState run, PokelolChampion champion) => champion.Status == "alive" && EggWait(run, champion) == 0;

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
        /// rest are done (never a shiny before rules version 6). A game played with it does not count.
        /// </summary>
        /// <param name="champion">Champion.</param>
        /// <returns>True when resting.</returns>
        public static bool IsResting(PokelolChampion? champion)
            => champion is not null && champion.Status == "alive" && champion.RestLeft > 0;

        /// <summary>
        /// Whether a champion is out for its next game: resting, or frozen (from rules version 6).
        /// </summary>
        /// <param name="champion">Champion.</param>
        /// <returns>True when it is.</returns>
        public static bool IsOut(PokelolChampion? champion)
            => IsResting(champion) || (champion is not null && champion.Status == "alive" && champion.Ailment?.Kind == "freeze");

        /// <summary>
        /// Whether a champion can be played at the next game: living, neither resting nor frozen, and owned in League when the
        /// owned champions are known.
        /// </summary>
        /// <param name="champion">Champion.</param>
        /// <param name="ownedChampions">Keys of the champions owned, null when unknown.</param>
        /// <param name="gone">Keys of the champions banned or taken in the game judged, null when none is known.</param>
        /// <returns>True when it can.</returns>
        public static bool IsPlayable(PokelolChampion champion, ISet<string>? ownedChampions, ISet<string>? gone = null)
            => champion.Status == "alive" && !IsOut(champion) && CanPick(champion, ownedChampions, gone);

        /// <summary>
        /// Whether a champion resting or frozen cannot be played: only while another champion of the team can. When nobody
        /// else can (a lone champion, every other one out too or not owned in League), it plays and the game counts —
        /// otherwise no game would count any more, and a rest only ends on games that count.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="champion">Champion.</param>
        /// <param name="ownedChampions">Keys of the champions owned, null when unknown.</param>
        /// <param name="gone">Keys of the champions banned or taken in the game judged, null when none is known.</param>
        /// <returns>True when a game played with it does not count.</returns>
        public static bool IsBlocked(PokelolRunState run, PokelolChampion? champion, ISet<string>? ownedChampions = null, ISet<string>? gone = null)
            => IsOut(champion) && HasOtherPlayable(run, champion!, ownedChampions, gone);

        /// <summary>
        /// The champions the player could not pick in a game. The one they banned themselves does not count: it was theirs to keep. As
        /// Riot only says which side made a ban, and not who, every ban of their side may be theirs until the desktop app, which
        /// reads the champion select, tells which one is.
        /// </summary>
        /// <param name="gone">Keys of the champions banned by the other side, or picked by someone else.</param>
        /// <param name="teamBans">Keys of the champions the player's side banned.</param>
        /// <param name="ownBan">Key of the champion the player banned, null when unknown.</param>
        /// <returns>The keys.</returns>
        public static HashSet<string> Unpickable(IEnumerable<string> gone, IEnumerable<string> teamBans, string? ownBan)
            => gone.Concat(teamBans.Where(key => ownBan is not null && key != ownBan)).ToHashSet();

        /// <summary>
        /// Whether the player had to play off the team (from rules version 6): the team has living champions, and none could be
        /// picked, each banned, taken, not owned in League, or resting or frozen as announced before the game. Never with a
        /// team without a living champion: a wheel left unspun would give games without a risk.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="ownedChampions">Keys of the champions owned, null when unknown (then every champion counts).</param>
        /// <param name="gone">Keys of the champions banned or taken in the game judged, null when none is known.</param>
        /// <returns>True when a game played off the team counts.</returns>
        public static bool MustPlayOffTeam(PokelolRunState run, ISet<string>? ownedChampions, ISet<string>? gone)
        {
            var team = PokelolEngine.TeamChamps(run).Where(c => c.Status == "alive").ToList();
            return run.Version >= PokelolEngine.RulesV6 && team.Count > 0 && team.All(c => !CanPick(c, ownedChampions, gone) || IsBlocked(run, c, ownedChampions));
        }

        /// <summary>
        /// Whether the team has another living champion that can be played: neither resting nor frozen, and owned in League when the
        /// owned champions are known (since 2026-12-13: a champion the player cannot pick is no fallback). Without one,
        /// a resting champion plays normally.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="champion">Champion left aside.</param>
        /// <param name="ownedChampions">Keys of the champions owned, null when unknown (then every champion counts).</param>
        /// <param name="gone">Keys of the champions banned or taken in the game judged, null when none is known.</param>
        /// <returns>True when someone else can be played.</returns>
        public static bool HasOtherPlayable(PokelolRunState run, PokelolChampion champion, ISet<string>? ownedChampions = null, ISet<string>? gone = null)
            => PokelolEngine.TeamChamps(run).Any(c => c.Uid != champion.Uid && IsPlayable(c, ownedChampions, gone));

        /// <summary>
        /// Whether the player can pick a champion in League.
        /// </summary>
        /// <param name="champion">Champion.</param>
        /// <param name="ownedChampions">Keys of the champions owned, null when unknown (then every champion counts).</param>
        /// <param name="gone">Keys of the champions banned or taken in the game judged, null when none is known.</param>
        /// <returns>True unless it is known not to be owned, or gone.</returns>
        public static bool CanPick(PokelolChampion champion, ISet<string>? ownedChampions, ISet<string>? gone = null)
            => ownedChampions?.Contains(champion.Key) != false && gone?.Contains(champion.Key) != true;

        /// <summary>
        /// The capture game's event.
        /// </summary>
        /// <returns>The event.</returns>
        public static PokelolGameEvent CaptureEvent() => new PokelolGameEvent { Kind = "capture", Label = "Game de capture : gagne-la et une roue s’ouvre" };

        /// <summary>
        /// Draws what a game that is not a capture game is worth: most often nothing; rarely
        /// (<see cref="PokelolRules.EventChance"/>) a double XP or an objective.
        /// </summary>
        /// <param name="rules">Rules.</param>
        /// <param name="loot">Whether objectives pay a chest (rules version 5) rather than shop gold.</param>
        /// <param name="rng">Random source in [0, 1).</param>
        /// <returns>The event, or null.</returns>
        public static PokelolGameEvent? DrawEvent(PokelolRules rules, bool loot, Func<double> rng)
        {
            if (rng() * 100 >= rules.EventChance)
            {
                return null;
            }

            if (rng() * 100 < rules.DoubleXpShare)
            {
                return new PokelolGameEvent { Kind = "doubleXp", Label = "Double XP : une victoire vaut deux niveaux" };
            }

            T Pick<T>(IReadOnlyList<T> list) => list[Math.Min(list.Count - 1, (int)Math.Floor(rng() * list.Count))];
            PokelolGameEvent ev;
            if (loot)
            {
                var (type, n) = Pick(LootObjectives);
                ev = new PokelolGameEvent { Kind = "objective", Type = type, N = n, Reward = "loot", Item = type == "item" ? Pick(ObjectiveItems).Id : null };
            }
            else
            {
                var (type, options) = Pick(Objectives);
                var (n, gold) = Pick(options);
                ev = new PokelolGameEvent { Kind = "objective", Type = type, N = n, Gold = gold };
            }

            ev.Label = ObjectiveLabel(ev);
            return ev;
        }

        /// <summary>
        /// The French label of a game objective.
        /// </summary>
        /// <param name="ev">Objective.</param>
        /// <returns>The label.</returns>
        public static string ObjectiveLabel(PokelolGameEvent ev)
        {
            var n = ev.N ?? 0;
            if (ev.Reward == "loot")
            {
                return ev.Type switch
                {
                    "soul" => "Prends l’âme du dragon avec ton équipe",
                    "kills" => $"Fais {n} kills ou plus ({SupportAssists(n)} assists si tu joues support)",
                    "item" => $"Finis la game avec {ObjectiveItems.First(x => x.Id == ev.Item).Name}",
                    "deathless" => "Finis la game sans mourir",
                    "kda" => $"Finis avec un KDA de {n} ou plus",
                    "baron" => "Prends au moins un Baron avec ton équipe",
                    "firstBlood" => "Prends le first blood avec ton équipe",
                    "kp" => $"Participe à {n} % des kills de ton équipe ou plus",
                    _ => ev.Type ?? string.Empty,
                };
            }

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
        /// Whether a game met its objective: the threshold reached, and a win before rules version 5.
        /// </summary>
        /// <param name="ev">Objective.</param>
        /// <param name="rec">The game's record.</param>
        /// <param name="g">The game.</param>
        /// <returns>True when met.</returns>
        public static bool ObjectiveMet(PokelolGameEvent ev, PokelolGameRecord rec, PokelolNormalizedGame g)
        {
            var loot = ev.Reward == "loot";
            if (!rec.Win && !loot)
            {
                return false;
            }

            var n = ev.N ?? 0;
            var minutes = Math.Max(1, rec.Duration / 60.0);
            return ev.Type switch
            {
                "kills" => rec.Kills >= n || (loot && rec.Position == "UTILITY" && rec.Assists >= SupportAssists(n)),
                "item" => ev.Item is int item && rec.Items.Contains(item),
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
            if (champion.Status == "alive" && !IsPrivileged(run, champion.Shiny) && run.Pc.Contains(champion.Uid))
            {
                // On the PC a champion never leaves: its affinity only drops to 0.
                return risks;
            }

            if (champion.Status != "alive" || IsPrivileged(run, champion.Shiny) || !run.Team.Contains(champion.Uid) || champion.Affinity > 0)
            {
                return risks;
            }

            var idle = champion.Idle;
            const string Fix = "Joue-le à la prochaine game (affinité +1) ou donne-lui une friandise. Au PC, il ne risque rien.";
            if (r.LeaveChances is { Count: > 0 } && r.NeglectAfter > 0 && idle >= r.NeglectAfter)
            {
                // Sad (rules from 2026-12-12): each game without it may make it leave, more and more likely.
                var next = LeaveChanceAt(r, idle + 1);
                var sure = next >= 100;
                var then = r.LeaveAfter > 0 && !sure ? $" À {r.LeaveAfter} games, il part pour de bon." : string.Empty;
                risks.Add(new PokelolLeaveRisk
                {
                    Kind = "sad",
                    Level = next >= 50 ? "critical" : "warn",
                    Short = sure ? "Triste · part à la prochaine" : next > 0 ? $"Triste · {next} % de départ" : "Triste",
                    Reason = sure
                        ? $"À 0 d’affinité depuis {idle} games : à la prochaine game sans lui, il part pour de bon."
                        : next > 0
                            ? $"À 0 d’affinité depuis {idle} games : à la prochaine game sans lui, {next} % de risque qu’il parte.{then}"
                            : $"À 0 d’affinité depuis {idle} games.{then}",
                    Fix = Fix,
                });
            }
            else if (r.LeaveChance >= 100 && r.NeglectAfter > 0 && idle >= r.NeglectAfter)
            {
                // Sad, counted out of LeaveAfter: at the end of it, it leaves for sure.
                var left = r.LeaveAfter > 0 ? r.LeaveAfter - idle : 0;
                risks.Add(new PokelolLeaveRisk
                {
                    Kind = "sad",
                    Level = left <= 2 ? "critical" : "warn",
                    Short = r.LeaveAfter > 0 ? $"Triste {idle}/{r.LeaveAfter}" : "Triste",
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
                    Short = $"{r.LeaveChance} % de départ / game",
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
                    Short = "Triste",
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
        /// <param name="version">The run's version of the rules: less gold from version 6.</param>
        /// <returns>Gold, team changes, egg rarity and text, or null.</returns>
        public static (int Gold, int TeamChanges, string? Egg, string Text)? StreakBonus(int streak, int version) => streak switch
        {
            3 when version >= PokelolEngine.RulesV6 => (20, 0, null, "+20 or"),
            5 when version >= PokelolEngine.RulesV6 => (0, 1, null, "1 changement d’équipe"),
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

        // A support is not asked for kills: twice as many assists do.
        private static double SupportAssists(double kills) => kills * 2;

        // What the rules set a price for: the shop's items, and those the merchant sells to hold.
        private static IEnumerable<PokelolShopItem> Priced() => ShopItems.Concat(PokelolEngine.HeldItems);
    }
}
