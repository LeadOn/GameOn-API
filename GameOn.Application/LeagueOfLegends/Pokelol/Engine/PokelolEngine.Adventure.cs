// <copyright file="PokelolEngine.Adventure.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;

    /// <content>
    /// Version 5 of the rules: evolutions into the skins owned, chests, the PC at random, the Poké Ball and Team Rocket.
    /// </content>
    public static partial class PokelolEngine
    {
        /// <summary>
        /// The level of the first evolution (<see cref="RulesV5"/>); the second comes at the rules' last level.
        /// </summary>
        public const int FirstEvolutionLevel = 5;

        /// <summary>
        /// The level that opens the last evolution, the only one before rules version 5.
        /// </summary>
        public const int LastEvolutionLevel = 10;

        // Team Rocket leaves the player alone for this many games that count between two attacks, and at the start.
        private const int RocketTruce = 12;

        // How many games a theft lasts, drawn between the two: from rules version 6 the game that follows them must be won, or the
        // wait starts again; before, the champions came back by themselves.
        private const int RocketMin = 1;
        private const int RocketMax = 3;
        private const int OldRocketMin = 3;
        private const int OldRocketMax = 6;

        /// <summary>
        /// The evolution a champion may have now, null without one: before rules version 5, a level too low, or both done. A
        /// shiny keeps the skin it wears: it has none before rules version 6, then evolves for its health points alone.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="c">Champion.</param>
        /// <param name="ctx">Engine context, owned skins and their values set.</param>
        /// <returns>The evolution, with the skins it may take or why it cannot happen: it needs a skin owned.</returns>
        public static PokelolEvolutionOfferDto? EvolutionOffer(PokelolRunState run, PokelolChampion c, PokelolContext ctx)
        {
            if (run.Version < (c.Shiny ? RulesV6 : RulesV5) || c.Status != "alive" || c.EvolutionStage >= 2)
            {
                return null;
            }

            var stage = c.EvolutionStage + 1;
            if (c.Level < EvolutionLevel(run, stage))
            {
                return null;
            }

            var offer = new PokelolEvolutionOfferDto { Stage = stage };
            if (c.Shiny)
            {
                return offer;
            }

            var meta = ctx.Catalog.ChampionByKey(c.Key);
            if (ctx.OwnedSkins is null || meta is null)
            {
                offer.Problem = "Tes skins ne sont pas encore connus : ouvre l’app JungleDiff et ton client LoL pour les lire.";
                return offer;
            }

            // The skins owned but the one it wears and those it already earned, split by value: the cheap half first, the dear half last. One skin in
            // the middle, or alone, is in both.
            var mine = ctx.OwnedSkins.TryGetValue(c.Key, out var nums)
                ? ctx.SkinValues.Sorted(meta).Where(s => nums.Contains(s.Num) && s.Num != c.SkinNum && c.EvolvedSkins.All(x => x.Num != s.Num)).ToList()
                : new List<DataDragonSkin>();
            if (mine.Count == 0)
            {
                offer.Problem = $"Tu n’as aucun autre skin de {c.Name} : son évolution l’attend, dès que tu en auras un.";
                return offer;
            }

            var half = (mine.Count + 1) / 2;
            offer.Skins = (stage == 1 ? mine.Take(half) : mine.TakeLast(half)).Select(s => new PokelolSkinDto { Num = s.Num, Name = s.Name }).ToList();
            return offer;
        }

        /// <summary>
        /// The level that opens an evolution, within the rules' highest level.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="stage">Which evolution: 1 or 2, the last and the only one before rules version 5.</param>
        /// <returns>The level.</returns>
        public static int EvolutionLevel(PokelolRunState run, int stage) => Math.Min(stage == 1 ? FirstEvolutionLevel : LastEvolutionLevel, run.Rules.MaxLevel);

        /// <summary>
        /// Dresses a champion as often as its owner likes: an evolved one in its base skin or in one it earned by evolving, a
        /// shiny in any skin of its champion (from rules version 6).
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">Champion UID.</param>
        /// <param name="skin">Skin number, 0 for the base skin.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome WearSkin(PokelolRunState run, string uid, int skin, DataDragonCatalog catalog)
        {
            var c = GetChamp(run, uid) ?? Fail<PokelolChampion>("Champion introuvable.");
            NotAway(c);
            var free = FreeSkins(run, c, catalog);
            if (c.Status != "alive" || (free ?? c.EvolvedSkins).Count == 0)
            {
                Fail("Seul un champion évolué et en vie change de skin.");
            }

            var name = skin == 0 ? BaseSkinName : (free ?? c.EvolvedSkins).FirstOrDefault(s => s.Num == skin)?.Name;
            c.SkinName = name ?? Fail<string>(free is null ? $"{Short(c)} n’a pas obtenu ce skin en évoluant." : $"Ce skin de {c.Name} n’existe pas.");
            c.SkinNum = skin;
            return new PokelolOutcome();
        }

        /// <summary>
        /// In how many games that count the PC opens next, at the earliest and at the latest.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>The range: from rules version 5 the exact game is drawn and not told.</returns>
        public static PokelolPcAccessDto PcAccess(PokelolRunState run)
        {
            if (run.Version < RulesV5)
            {
                var every = Math.Max(1, run.Rules.TeamChangeEvery);
                var left = every - (run.ValidGames % every);
                return new PokelolPcAccessDto { From = left, To = left };
            }

            var waited = run.ValidGames - run.LastPcAccess;
            return new PokelolPcAccessDto { From = Math.Max(1, run.Rules.PcAccessMin - waited), To = Math.Max(1, run.Rules.PcAccessMax - waited) };
        }

        /// <summary>
        /// Opens a chest: the item it holds is drawn now and goes to the bag.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="lootId">Chest ID.</param>
        /// <param name="ctx">Engine context.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome OpenLoot(PokelolRunState run, string lootId, PokelolContext ctx)
        {
            var box = run.Loot.FirstOrDefault(x => x.Id == lootId) ?? Fail<PokelolLootBox>("Coffre introuvable.");
            if (box.OpenedOn is not null)
            {
                Fail("Ce coffre est déjà ouvert.");
            }

            var loot = PokelolRuleBook.LootOf(run.Version);
            var roll = ctx.Rng.Next(loot.Sum(x => x.Weight));
            var item = loot.First(x => (roll -= x.Weight) < 0).Item;
            box.OpenedOn = ctx.Now;
            box.Item = item.Id;
            run.Inventory[item.Id] = Count(run.Inventory, item.Id) + 1;
            Log(run, "loot", $"Coffre ouvert : {item.Name}", ctx.Now, box.GameNo);
            return new PokelolOutcome { Toasts = { Toast("loot", item.Name, item.Description) } };
        }

        /// <summary>
        /// The champion an armed Poké Ball is thrown at: the first one killed that is not in the run. The one seen first
        /// during the game (live status) wins over the timeline, so the end of the game says the same.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="rec">The game's record.</param>
        /// <param name="g">The game.</param>
        /// <param name="held">Keys of the champions of the run.</param>
        /// <returns>The champion's key, null without a ball or a target.</returns>
        private static string? BallTarget(PokelolRunState run, PokelolGameRecord rec, PokelolNormalizedGame g, IReadOnlySet<string> held)
        {
            if (!run.BallArmed)
            {
                return null;
            }

            // A support's assists count as they do for the drops, after the kills.
            var targets = g.Enemies.Where(e => !held.Contains(e.ChampionKey) && PokelolRuleBook.DropRolls(run.Rules, e.KillsByMe, e.AssistsByMe, rec.Position) > 0).ToList();
            var seen = run.LiveSkins?.GameId == rec.GameId ? run.LiveSkins.BallKey : null;
            return targets.OrderByDescending(e => e.ChampionKey == seen).ThenBy(e => e.FirstKillAt ?? int.MaxValue).FirstOrDefault()?.ChampionKey;
        }

        // The skin of a champion drawn by a wheel or an egg: from version 5 every champion arrives in its base skin, and
        // earns the player's own by evolving.
        private static (int Num, string Name, bool Pending) NewSkin(PokelolRunState run, DataDragonChampion? meta, bool shiny, PokelolContext ctx)
            => run.Version >= RulesV5 ? ArrivalSkin(meta, shiny, ctx) : RollSkin(ctx.OwnedSkins, meta, ctx.Rng.NextDouble);

        // A shiny wears its champion's dearest skin, the latest of them, owned or not; any other the base skin.
        private static (int Num, string Name, bool Pending) ArrivalSkin(DataDragonChampion? meta, bool shiny, PokelolContext ctx)
            => shiny && meta is not null && ctx.SkinValues.Sorted(meta).LastOrDefault() is { } best ? (best.Num, best.Name, false) : (0, BaseSkinName, false);

        private static PokelolOutcome EvolveIntoSkin(PokelolRunState run, PokelolChampion c, PokelolContext ctx)
        {
            var offer = EvolutionOffer(run, c, ctx) ?? Fail<PokelolEvolutionOfferDto>(c.Shiny && run.Version < RulesV6
                ? "Un shiny n’évolue pas : il porte déjà son plus beau skin."
                : c.EvolutionStage >= 2
                    ? $"{Short(c)} a atteint sa forme finale."
                    : $"L’évolution se débloque au niveau {EvolutionLevel(run, c.EvolutionStage + 1)}.");
            if (offer.Problem is not null)
            {
                Fail(offer.Problem);
            }

            if (!c.Shiny)
            {
                var skin = offer.Skins[ctx.Rng.Next(offer.Skins.Count)];
                c.SkinNum = skin.Num;
                c.SkinName = skin.Name;
                c.SkinPending = false;
                c.EvolvedSkins.Add(skin);
            }

            // From rules version 6 it gains health points: those it has as much as those it may have.
            var hp = run.Version >= RulesV6 ? run.Rules.EvolutionHp : 0;
            c.Hp = run.Version >= RulesV6 ? (c.Hp ?? MaxHp(run, c)) + hp : null;
            c.EvolutionStage = offer.Stage;
            c.RenameOpen = true;
            var gains = string.Join(" · ", new[] { c.Shiny ? null : c.SkinName, hp > 0 ? $"+{hp} PV" : null }.OfType<string>());
            Log(run, "evolve", $"{Short(c)} évolue{(offer.Stage == 2 ? " en sa forme finale" : string.Empty)} : {gains}", ctx.Now, champ: c.Uid);
            return new PokelolOutcome { Toasts = { Toast("level", $"{Short(c)} a évolué !", gains, c.ChampionId, c.Uid) } };
        }

        // The PC opens for one team change: from version 5 at a game drawn between the two bounds of the rules, else every
        // TeamChangeEvery games.
        private static bool PcOpens(PokelolRunState run)
        {
            if (run.Version < RulesV5)
            {
                return run.ValidGames % Math.Max(1, run.Rules.TeamChangeEvery) == 0;
            }

            return GamesLeft(run, "pc", run.Rules.PcAccessMin, run.Rules.PcAccessMax, run.LastPcAccess) <= 0;
        }

        // The games left before something that comes every so many of them, drawn between two bounds since the last time; 0 or
        // less when it is reached.
        private static int GamesLeft(PokelolRunState run, string what, int min, int max, int last)
            => Between(min, max, $"{what}:{run.Id}:{last}") - (run.ValidGames - last);

        // A number between two bounds, both included, drawn from a seed.
        private static int Between(int min, int max, string seed) => min + (int)(PokelolRandom.Hash01(seed) * (max - min + 1));

        private static void OpenPc(PokelolRunState run, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            var waited = run.ValidGames - run.LastPcAccess;
            run.LastPcAccess = run.ValidGames;
            GiveTeamChanges(run, 1, now);
            var plural = run.TeamChanges > 1 ? "s" : string.Empty;
            Log(run, "team_change", $"{(run.Version >= RulesV5 ? $"Le PC s’ouvre après {waited} games" : $"{Math.Max(1, run.Rules.TeamChangeEvery)} games")} : +1 changement d’équipe ({run.TeamChanges} disponible{plural})", now, rec.No);
            toasts.Add(Toast("info", "Changement d’équipe", $"+1 ({run.TeamChanges} disponible{plural}){(run.Version >= RulesV6 ? ", à utiliser avant ta prochaine game" : string.Empty)}"));
        }

        private static void GiveTeamChanges(PokelolRunState run, int count, DateTime now)
        {
            if (count > 0)
            {
                run.TeamChanges += count;
                run.TeamChangesOn = now;
            }
        }

        // From rules version 6 a team change is used before the next game, or lost: it is never kept for later.
        private static void LoseTeamChanges(PokelolRunState run, PokelolNormalizedGame g, int gameNo, DateTime now)
        {
            if (run.Version >= RulesV6 && run.TeamChanges > 0 && Follows(g, run.TeamChangesOn))
            {
                run.TeamChanges = 0;
                Log(run, "team_change", "Le PC se referme : changement d’équipe perdu, il fallait l’utiliser avant la game", now, gameNo);
            }
        }

        // Whether a game was launched after something was announced: one already going on could not take it into account. The
        // queue and the champion select come before the game starts, which the margin covers.
        private static bool Follows(PokelolNormalizedGame g, DateTime announced) => LaunchedOn(g) >= announced.AddMinutes(5);

        private static DateTime LaunchedOn(PokelolNormalizedGame g) => g.EndedOn.AddSeconds(-g.Duration);

        private static DateTime LaunchedOn(PokelolGameRecord rec) => rec.EndedOn.AddSeconds(-rec.Duration);

        private static string NoTeamChange(PokelolRunState run)
        {
            var when = run.Version >= RulesV5
                ? $"le PC s’ouvre toutes les {run.Rules.PcAccessMin} à {run.Rules.PcAccessMax} games, ou avec une Clé du PC (coffres)"
                : $"1 toutes les {run.Rules.TeamChangeEvery} games";
            return $"Pas de changement d’équipe disponible : {when}, ou un Ticket d’équipe en boutique.";
        }

        // The item an objective asks for is part of the build in its game: neither judged nor recorded. One already in the
        // champion's build stays there.
        private static List<int> WithoutObjectiveItem(List<int> items, PokelolChampion c, PokelolGameEvent? ev)
            => ev?.Item is not int asked || c.Kit.Items.Contains(asked) || c.Kit2?.Items.Contains(asked) == true || c.ExtraItems.Contains(asked)
                ? items
                : items.Where(id => id != asked).ToList();

        private static void EarnLoot(PokelolRunState run, PokelolGameEvent ev, PokelolGameRecord rec, string? art, DateTime now, List<PokelolToast> toasts)
        {
            run.Loot.Add(new PokelolLootBox { Id = $"l{++run.Seq}", GameNo = rec.No, Label = ev.Label });
            Log(run, "objective", $"Objectif réussi : {ev.Label} (un coffre à ouvrir)", now, rec.No, rec.Uid);
            toasts.Add(Toast("loot", "Objectif réussi !", $"{ev.Label} · un coffre t’attend", art));
        }

        // ───────────────────────── Team Rocket ─────────────────────────
        // Why a champion of the team is away for a while, held by Team Rocket or at the daycare; null when it is here.
        private static string? AwayText(PokelolChampion c) => c.Status switch
        {
            "stolen" => "est aux mains de la Team Rocket",
            "daycare" => "est à la Pension",
            _ => null,
        };

        private static void NotAway(PokelolChampion c)
        {
            if (AwayText(c) is { } away)
            {
                Fail($"{Short(c)} {away}.");
            }
        }

        // Rare, on the way to a game that is worth nothing special, one theft at a time. It never takes the last champion
        // that can be played: neither resting, frozen nor, when the owned champions are known, missing from the player's League.
        private static void RocketStrikes(PokelolRunState run, PokelolGameRecord rec, ISet<string>? ownedChampions, DateTime now, List<PokelolToast> toasts)
        {
            if (run.Version < RulesV5 || !IsLive(run) || run.Rocket is not null || run.NextEvent is not null
                || run.ValidGames - (run.LastRocketGame ?? 0) < RocketTruce
                || PokelolRandom.Hash01($"rocket:{run.Id}:{run.ValidGames}") * 100 >= run.Rules.RocketChance * (run.Path?.Kind == "town" ? TownRocketFactor : 1))
            {
                return;
            }

            var team = TeamChamps(run).Where(c => c.Status == "alive").ToList();
            if (team.Count(c => !PokelolRuleBook.IsOut(c)) < 2)
            {
                return;
            }

            // Two at most, and someone fit to play is always left: the one kept is drawn first.
            double Roll(string what) => PokelolRandom.Hash01($"rocket-{what}:{run.Id}:{run.ValidGames}");
            var fit = team.Where(c => PokelolRuleBook.IsPlayable(c, ownedChampions)).ToList();
            if (fit.Count == 0)
            {
                return;
            }

            var kept = fit[(int)(Roll("kept") * fit.Count)];
            var stolen = team.Where(c => c != kept).OrderBy(c => Roll(c.Uid)).Take(team.Count > 3 && Roll("two") < 0.5 ? 2 : 1).ToList();
            foreach (var c in stolen)
            {
                c.Status = "stolen";
                c.RenameOpen = false;
            }

            run.Rocket = new PokelolRocket { Uids = stolen.Select(c => c.Uid).ToList(), Since = run.ValidGames, GameNo = rec.No, On = now };
            run.LastRocketGame = run.ValidGames;
            rec.Rocket = "theft";
            var names = Names(stolen);
            Log(run, "rocket", $"La Team Rocket attaque et vole {names} !", now, rec.No, stolen[0].Uid);
            toasts.Add(Toast("rocket", "La Team Rocket attaque !", $"{names} : volé{(stolen.Count > 1 ? "s" : string.Empty)}. {(run.Version >= RulesV6 ? $"Dans {RocketMin} à {RocketMax} games, il faudra gagner pour tout récupérer." : "Gagne ta prochaine game pour tout récupérer, sinon il faudra attendre.")}", stolen[0].ChampionId));
        }

        private static int RocketWait(PokelolRunState run, PokelolRocket theft) => Between(RocketMin, RocketMax, $"rocket-length:{run.Id}:{theft.Since}");

        private static bool IsRescueNext(PokelolRunState run, PokelolRocket theft) => run.ValidGames - theft.Since >= RocketWait(run, theft);

        // From rules version 6, once the games drawn are played, the next one is the rescue: won, they come back; lost, Team Rocket
        // keeps them for as many games drawn again. Before, won back by the first game after the theft, else by waiting.
        private static void RocketEnds(PokelolRunState run, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            if (run.Rocket is not { } theft)
            {
                return;
            }

            var games = run.ValidGames - theft.Since;
            if (run.Version >= RulesV6)
            {
                if (games > RocketWait(run, theft))
                {
                    if (rec.Win)
                    {
                        ReturnStolen(run, "repris à la Team Rocket", rec, now, toasts);
                        return;
                    }

                    theft.Since = run.ValidGames;
                    var names = Names(run.Champions.Where(c => c.Status == "stolen"));
                    Log(run, "rocket", $"La Team Rocket s’échappe avec {names}", now, rec.No);
                    toasts.Add(Toast("rocket", "La Team Rocket s’échappe !", $"{names} : encore {RocketMin} à {RocketMax} games avant de pouvoir retenter."));
                }

                theft.Rescue = IsRescueNext(run, theft);
            }
            else if (games == 1 && rec.Win)
            {
                ReturnStolen(run, "repris à la Team Rocket", rec, now, toasts);
            }
            else if (games >= Between(OldRocketMin, OldRocketMax, $"rocket-length:{run.Id}:{theft.Since}"))
            {
                ReturnStolen(run, "relâché par la Team Rocket", rec, now, toasts);
            }
        }

        private static void ReturnStolen(PokelolRunState run, string how, PokelolGameRecord? rec, DateTime now, List<PokelolToast> toasts)
        {
            var back = run.Champions.Where(c => c.Status == "stolen").ToList();
            foreach (var c in back)
            {
                c.Status = "alive";
            }

            run.Rocket = null;
            if (rec is not null)
            {
                rec.Rocket = "rescue";
            }

            if (back.Count > 0)
            {
                Log(run, "rocket", $"{Names(back)} : {how}", now, rec?.No, back[0].Uid);
                toasts.Add(Toast("capture", back.Count > 1 ? "Ils sont de retour !" : $"{Short(back[0])} est de retour !", $"{Names(back)} : {how}", back[0].ChampionId));
            }
        }

        private static string Names(IEnumerable<PokelolChampion> champions) => string.Join(" et ", champions.Select(Short));
    }
}
