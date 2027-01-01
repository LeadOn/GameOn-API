// <copyright file="PokelolEngine.Health.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;

    /// <content>
    /// Version 6 of the rules: health points, what a death may bring with it, the Pokémon Center and the trapped PC.
    /// </content>
    public static partial class PokelolEngine
    {
        // How many games a poison or a burn lasts: drawn between the two.
        private const int AilmentMin = 3;
        private const int AilmentMax = 5;

        // A poison, a burn or a blizzard takes one health point per this many seconds played.
        private const int AilmentSeconds = 300;

        // What a champion may suffer from: its name, how the champion is then, the item that cures it and how it is after.
        private static readonly IReadOnlyDictionary<string, (string Name, string State, string Cure, string Cured)> Ailments = new Dictionary<string, (string, string, string, string)>
        {
            ["poison"] = ("poison", "empoisonné", "antidote", "n’est plus empoisonné"),
            ["burn"] = ("brûlure", "brûlé", "burnHeal", "n’est plus brûlé"),
            ["freeze"] = ("gel", "gelé", "iceHeal", "est dégelé"),
        };

        /// <summary>
        /// Why a champion is out for its next game (PokelolRuleBook.IsOut), in French.
        /// </summary>
        /// <param name="c">Champion, resting or frozen.</param>
        /// <returns>The sentence, without its full stop.</returns>
        public static string OutText(PokelolChampion c)
        {
            var (what, left) = PokelolRuleBook.IsResting(c) ? ("se repose", c.RestLeft) : ("est gelé", c.Ailment?.Left ?? 1);
            return $"{Display(c)} {what} (encore {left} game{(left > 1 ? "s" : string.Empty)} sans lui)";
        }

        /// <summary>
        /// In how many games that count the team reaches the next Pokémon Center.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>1 when the next game leads to it; null before rules version 6.</returns>
        public static int? CenterIn(PokelolRunState run)
            => run.Version < RulesV6 ? null : Math.Max(1, CenterWait(run));

        /// <summary>
        /// The skins a champion may wear whenever its owner likes: from rules version 6 a shiny takes any of its champion's.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="c">Champion.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <returns>The skins, base skin excluded; null for a champion that has no such choice.</returns>
        public static List<PokelolSkinDto>? FreeSkins(PokelolRunState run, PokelolChampion c, DataDragonCatalog catalog)
            => c.Shiny && c.Status == "alive" && run.Version >= RulesV6
                ? catalog.ChampionByKey(c.Key)?.RealSkins.Where(s => s.Num != 0).Select(s => new PokelolSkinDto { Num = s.Num, Name = s.Name }).ToList()
                : null;

        /// <summary>
        /// The most health points a champion may have: each evolution raises it.
        /// </summary>
        /// <param name="run">Run, from rules version 6.</param>
        /// <param name="c">Champion.</param>
        /// <returns>Its maximum.</returns>
        public static int MaxHp(PokelolRunState run, PokelolChampion c) => run.Rules.ChampionHp + (run.Rules.EvolutionHp * c.EvolutionStage);

        private static int CenterWait(PokelolRunState run)
            => GamesLeft(run, "center", run.Rules.CenterMin, run.Rules.CenterMax, run.LastCenter);

        // What the game takes from the champion played: its deaths, more in a defeat (less for the best player of the losing
        // team) and more still in a surrender, but no more than in a win with a teammate AFK, then the poison or the burn it
        // already had. Dead for good at 0, won or lost.
        private static void TakeDamage(PokelolRunState run, PokelolChampion played, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            var r = run.Rules;
            var hurt = new PokelolWounds { Factor = rec.Win || rec.AfkTeammate ? 1 : rec.Surrender ? r.SurrenderHpFactor : rec.Ace ? Math.Min(r.AceHpFactor, r.DefeatHpFactor) : r.DefeatHpFactor };
            var sky = rec.Region?.Id;
            var dodge = Chance(r.DodgeChance, (rec.Weather == "fog", PokelolRuleBook.FogDodgeChance), (sky == "dodge", SunDodgeChance), (sky == "shadow", ShadowDodgeChance), (Holds(played, "brightPowder"), PowderDodgeChance), (sky == "lost", 0));
            var criticalChance = Chance(r.CriticalChance, (rec.Weather == "storm", PokelolRuleBook.StormCriticalChance), (rec.Path == "grass", GrassCriticalChance), (sky == "insulated", 0));

            // The first deaths are critical hits for sure: the lightning's, then the first to the nemesis.
            var sure = sky == "insulated" ? 0 : (sky == "struck" ? 1 : 0) + (rec.Nemesis?.Struck == true ? 1 : 0);
            var units = 0;
            for (var n = 1; n <= rec.Deaths; n++)
            {
                var roll = PokelolRandom.Hash01($"hit:{rec.GameId}:{n}") * 100;
                if (n > sure && roll < dodge)
                {
                    hurt.Dodges++;
                }
                else
                {
                    var critical = n <= sure || roll < dodge + criticalChance;
                    hurt.Criticals += critical ? 1 : 0;
                    units += critical ? 2 : 1;
                }
            }

            hurt.Blizzard = rec.Weather == "blizzard" && sky != "coldproof" ? rec.Duration / AilmentSeconds : 0;
            hurt.Trial = rec.Trial is { Done: false } missed ? missed.Hp : 0;
            var before = played.Hp ?? MaxHp(run, played);
            var deaths = units * r.DeathHp * hurt.Factor;
            deaths = !rec.Win && Holds(played, "assaultVest") ? (int)Math.Round(deaths * VestFactor) : deaths;
            var hits = deaths + hurt.Blizzard + hurt.Trial;

            // The poison only works while the champion plays, the burn on the bench too (Burn). The poison never kills by itself,
            // it leaves one health point; the burn may kill.
            var ailment = played.Ailment?.Kind == "freeze" ? null : played.Ailment;
            if (ailment is not null)
            {
                var full = rec.Duration / AilmentSeconds;
                hurt.Ailment = ailment.Kind == "poison" ? Math.Clamp(before - hits - 1, 0, full) : full;
                PassAilment(played);
            }

            hurt.Lost = Math.Min(before, hits + hurt.Ailment);
            if (hurt.Lost == before && Holds(played, "focusBand"))
            {
                // It holds on by a thread, and the band breaks for good.
                hurt.Lost--;
                hurt.Saved = true;
                played.Held = null;
                toasts.Add(Toast("warn", $"{Short(played)} s’accroche !", "La Ceinture Force encaisse le coup fatal, puis se casse.", played.ChampionId));
            }

            hurt.Left = before - hurt.Lost;
            played.Hp = hurt.Left;
            rec.Wounds = hurt;
            if (hurt.Lost > 0 || hurt.Dodges > 0)
            {
                var parts = new[]
                {
                    rec.Surrender ? "abandon" : null,
                    rec.AfkTeammate ? "allié AFK" : null,
                    hurt.Criticals > 0 ? $"{hurt.Criticals} coup{Plural(hurt.Criticals)} critique{Plural(hurt.Criticals)}" : null,
                    hurt.Dodges > 0 ? $"{hurt.Dodges} esquive{Plural(hurt.Dodges)}" : null,
                    hurt.Ailment > 0 ? $"{hurt.Ailment} PV de {Ailments[ailment!.Kind].Name}" : null,
                    hurt.Blizzard > 0 ? $"{hurt.Blizzard} PV de blizzard" : null,
                    hurt.Trial > 0 ? $"{hurt.Trial} PV de défi raté" : null,
                    hurt.Saved ? "sauvé par la Ceinture Force" : null,
                }.OfType<string>().ToList();
                var details = parts.Count > 0 ? $" ({string.Join(", ", parts)})" : string.Empty;
                Log(run, "damage", $"{Short(played)} perd {hurt.Lost} PV{details} : {hurt.Left}/{MaxHp(run, played)}", now, rec.No, played.Uid);
            }

            if (hurt.Left == 0)
            {
                Fall(run, played, "hp", rec, now, toasts);
                return;
            }

            Recover(run, played, rec, now);
            CatchAilment(run, played, rec, now, toasts);
        }

        // What the item held and a weather its region likes give back after the game.
        private static void Recover(PokelolRunState run, PokelolChampion played, PokelolGameRecord rec, DateTime now)
        {
            var given = (Holds(played, "leftovers") ? LeftoversHp : 0) + rec.Region?.Id switch
            {
                "heal" => LikedHeal,
                "healWin" when rec.Win => LikedHeal,
                "feast" => Math.Min(FeastMax, rec.Kills),
                _ => 0,
            };
            var hp = Math.Min(MaxHp(run, played), played.Hp!.Value + given);
            if (hp > played.Hp)
            {
                rec.Wounds!.Healed = hp - played.Hp.Value;
                rec.Wounds.Left = hp;
                played.Hp = hp;
                Log(run, "healed", $"{Short(played)} récupère {rec.Wounds.Healed} PV : {hp}/{MaxHp(run, played)}", now, rec.No, played.Uid);
            }
        }

        // The chance of something in a game: the rules', raised to the highest of what applies, or none at all when something
        // rules it out.
        private static int Chance(int usual, params (bool Applies, int Chance)[] others)
        {
            var applied = others.Where(x => x.Applies).Select(x => x.Chance).ToList();
            return applied.Contains(0) ? 0 : applied.Append(usual).Max();
        }

        // The burnt champions who did not play burn all the same, in the team as in the PC, as long as the game lasted: it takes
        // their health points, may kill them, and the game counts among those it lasts.
        private static void Burn(PokelolRunState run, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            foreach (var c in run.Champions.Where(c => c.Status == "alive" && c.Uid != rec.Uid && c.Ailment?.Kind == "burn"))
            {
                var before = c.Hp ?? MaxHp(run, c);
                var lost = Math.Min(before, rec.Duration / AilmentSeconds);
                c.Hp = before - lost;
                PassAilment(c);
                Log(run, "damage", $"{Short(c)} brûle sans jouer et perd {lost} PV : {c.Hp}/{MaxHp(run, c)}", now, rec.No, c.Uid);
                if (c.Hp == 0)
                {
                    Fall(run, c, "hp", rec, now, toasts);
                }
            }
        }

        // One game less of what a champion suffers from.
        private static void PassAilment(PokelolChampion c)
        {
            if (--c.Ailment!.Left <= 0)
            {
                c.Ailment = null;
            }
        }

        // Each death to a champion who poisons, burns or freezes may pass it on, and any death may freeze under the snow. One
        // at a time: the first caught stays.
        private static void CatchAilment(PokelolRunState run, PokelolChampion played, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            if (played.Ailment is not null || rec.Region?.Id == "statusproof")
            {
                return;
            }

            foreach (var e in rec.Enemies)
            {
                if (e.Id is null || !PokelolRuleBook.Ailing.TryGetValue(e.Id, out var kind) || kind == WardedOff(rec.Weather) || (kind == "freeze" && rec.Region?.Id == "coldproof"))
                {
                    continue;
                }

                var chance = kind == "freeze" ? run.Rules.FreezeChance : run.Rules.AilmentChance;
                if (!Enumerable.Range(1, e.KilledMe).Any(n => PokelolRandom.Hash01($"ailment:{rec.GameId}:{e.Key}:{n}") * 100 < chance))
                {
                    continue;
                }

                Ail(run, played, kind, e.Name, $"ailment-length:{rec.GameId}:{e.Key}", rec, now, toasts);
                return;
            }

            var snow = rec.Weather != "snow" ? 0 : rec.Region?.Id switch { "coldproof" => 0, "numb" => NumbFreezeChance, _ => PokelolRuleBook.SnowFreezeChance };
            if (Enumerable.Range(1, rec.Deaths).Any(n => PokelolRandom.Hash01($"snow:{rec.GameId}:{n}") * 100 < snow))
            {
                Ail(run, played, "freeze", "la neige", string.Empty, rec, now, toasts);
            }
        }

        private static void Ail(PokelolRunState run, PokelolChampion played, string kind, string from, string seed, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            var left = kind == "freeze" ? 1 : Between(AilmentMin, AilmentMax, seed);
            played.Ailment = new PokelolAilment { Kind = kind, Left = left, From = from };
            rec.Wounds!.Caught = kind;
            var (_, state, cure, _) = Ailments[kind];
            var effect = kind == "freeze"
                ? $"Impossible de le jouer à la prochaine game, sauf avec un {ItemName(cure)}."
                : $"1 PV de moins toutes les 5 minutes de jeu, pendant {(kind == "burn" ? $"{left} games, qu’il joue ou non" : $"ses {left} prochaines games")}. Un {ItemName(cure)} le soigne.";
            Log(run, "ailment", $"{Short(played)} est {state} par {from}", now, rec.No, played.Uid);
            toasts.Add(Toast("warn", $"{Short(played)} est {state}", effect, played.ChampionId));
        }

        // A freeze lasts one game that counts, whoever played it.
        private static void Thaw(PokelolRunState run, PokelolGameRecord rec, DateTime now)
        {
            foreach (var c in run.Champions.Where(c => c.Status == "alive" && c.Ailment?.Kind == "freeze"))
            {
                PassAilment(c);
                if (c.Ailment is null)
                {
                    Log(run, "ailment", $"{Short(c)} est dégelé", now, rec.No, c.Uid);
                }
            }
        }

        // The Pokémon Center on the way: the whole team back to full health and cured, the PC left out.
        private static void ReachCenter(PokelolRunState run, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            run.LastCenter = run.ValidGames;
            rec.Center = true;
            foreach (var c in TeamChamps(run).Where(c => c.Status == "alive"))
            {
                c.Hp = MaxHp(run, c);
                c.Ailment = null;
            }

            Log(run, "center", "Centre Pokémon : toute l’équipe est soignée", now, rec.No);
            toasts.Add(Toast("capture", "Centre Pokémon", "Toute l’équipe est soignée : PV et statuts. Pas le PC."));
        }

        // Rarely, the PC that opens is trapped: it opens nothing and swaps the team at random with the champions it holds. A
        // champion may stay, one swap at least happens, and someone who can be played is always left in the team.
        private static bool PcIsTrapped(PokelolRunState run)
            => run.Version >= RulesV6 && PcChamps(run).Any(c => c.Status == "alive")
                && PokelolRandom.Hash01($"pc-trap:{run.Id}:{run.ValidGames}") * 100 < run.Rules.PcTrapChance;

        private static void SpringTrap(PokelolRunState run, PokelolGameRecord rec, ISet<string>? ownedChampions, DateTime now, List<PokelolToast> toasts)
        {
            double Roll(string uid) => PokelolRandom.Hash01($"pc-swap:{run.Id}:{run.ValidGames}:{uid}");
            bool Fit(PokelolChampion c) => PokelolRuleBook.IsPlayable(c, ownedChampions);

            var arriving = PcChamps(run).Where(c => c.Status == "alive").OrderBy(c => Roll(c.Uid)).ToList();
            var swaps = new List<string>();
            foreach (var leaving in TeamChamps(run).Where(c => c.Status == "alive").OrderBy(c => Roll(c.Uid)).ToList())
            {
                var next = arriving.FirstOrDefault(c => Fit(c) || TeamChamps(run).Any(x => x != leaving && Fit(x)));
                if (next is null || (swaps.Count > 0 && Roll($"{leaving.Uid}:stays") < 0.5))
                {
                    continue;
                }

                arriving.Remove(next);
                run.Team[run.Team.IndexOf(leaving.Uid)] = next.Uid;
                run.Pc[run.Pc.IndexOf(next.Uid)] = leaving.Uid;
                swaps.Add($"{Short(leaving)} ↔ {Short(next)}");
            }

            if (swaps.Count == 0)
            {
                // Nobody to swap without leaving the team unable to play: the PC opens as usual.
                OpenPc(run, rec, now, toasts);
                return;
            }

            run.LastPcAccess = run.ValidGames;
            rec.PcTrap = string.Join(", ", swaps);
            Log(run, "pc_trap", $"Le PC était piégé ! Il échange l’équipe au hasard : {rec.PcTrap}", now, rec.No);
            toasts.Add(Toast("rocket", "Le PC était piégé !", $"Il a échangé ton équipe au hasard : {rec.PcTrap}"));
        }

        // A potion, a cure or both at once (the full restore), on any living champion, the PC's included.
        private static void Heal(PokelolRunState run, string itemId, PokelolChampion? c, DateTime now, PokelolOutcome outcome)
        {
            if (run.Path is { Kind: "dojo" } dojo)
            {
                Fail($"Le maître du Dojo refuse les remèdes : encore {dojo.Left} game{Plural(dojo.Left)} d’entraînement.");
            }

            if (c is null || c.Status != "alive")
            {
                Fail("Choisis un champion vivant.");
            }

            if (itemId is "potion" or "fullRestore")
            {
                var relief = itemId == "fullRestore" && c!.Ailment is { } ill ? $", {Ailments[ill.Kind].Cured}" : string.Empty;
                var max = MaxHp(run, c!);
                var hp = c!.Hp ?? max;
                if (hp >= max && relief.Length == 0)
                {
                    Fail($"{Short(c)} a déjà tous ses PV.");
                }

                c.Hp = Math.Min(max, hp + (itemId == "potion" ? PokelolRuleBook.PotionHp : PokelolRuleBook.FullRestoreHp));
                c.Ailment = relief.Length > 0 ? null : c.Ailment;
                Log(run, "item", $"{ItemName(itemId)} pour {Short(c)} : {hp} → {c.Hp} PV{relief}", now, champ: c.Uid);
                outcome.Toasts.Add(Toast("info", ItemName(itemId), $"{Short(c)} : {c.Hp}/{max} PV{relief}", c.ChampionId));
                return;
            }

            var (kind, cured) = Ailments.Where(x => x.Value.Cure == itemId).Select(x => (x.Key, x.Value.Cured)).First();
            if (c!.Ailment?.Kind != kind)
            {
                Fail($"{Short(c)} n’en a pas besoin.");
            }

            c.Ailment = null;
            Log(run, "item", $"{ItemName(itemId)} : {Short(c)} {cured}", now, champ: c.Uid);
            outcome.Toasts.Add(Toast("info", $"{Short(c)} {cured}", "Il est en pleine forme.", c.ChampionId));
        }

        // The champion falls for good: buried, against its lane opponent at the position actually played, not whoever killed
        // the most (a ganking jungler is not the matchup). One that did not play (Burn) falls to nobody.
        private static void Fall(PokelolRunState run, PokelolChampion c, string cause, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            var played = c.Uid == rec.Uid;
            rec.Died |= played;
            var against = played ? rec.Opponent ?? rec.Killer : null;
            Bury(run, c, cause, rec.No, against, played ? $"{rec.Kills}/{rec.Deaths}/{rec.Assists}" : null, now);
            Log(run, "death", $"{Short(c)} est mort·e", now, rec.No, c.Uid);
            toasts.Add(Toast("death", $"{Short(c)} est tombé·e", against is not null ? $"Gap par {against.Name}. Direction le mémorial." : "Direction le mémorial.", c.ChampionId));
        }

        // From rules version 6 a game is played with one build and the extra items, never with the two builds mixed: the one
        // it fits best, its free places (a build still incomplete) taken into account; the first when both fit.
        private static PokelolKit PlayedKit(PokelolChampion c, List<int> done, DataDragonCatalog catalog)
        {
            int Off(PokelolKit kit) => Math.Max(0, ItemsOutside(done, new[] { kit.Items }, c.ExtraItems, catalog).Count - (6 - kit.Items.Count));
            int Shared(PokelolKit kit) => done.Count(id => PokelolArchetypes.InBuildTree(id, kit.Items.ToHashSet(), catalog));
            return new[] { c.Kit, c.Kit2 }.OfType<PokelolKit>().OrderBy(Off).ThenByDescending(Shared).First();
        }

        private static string ItemName(string id) => PokelolRuleBook.ShopItems.Concat(PokelolRuleBook.Loot.Select(x => x.Item)).Concat(HeldItems).First(i => i.Id == id).Name;

        private static string Plural(int n) => n > 1 ? "s" : string.Empty;
    }
}
