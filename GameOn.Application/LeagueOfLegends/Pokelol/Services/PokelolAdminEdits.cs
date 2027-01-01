// <copyright file="PokelolAdminEdits.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using System.Security.Cryptography;
    using System.Text;
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Domain;
    using GameOn.External.DataDragon.Models;

    /// <summary>
    /// An admin's edit of a run, for the exceptional cases the rules did not foresee: the whole document is replaced,
    /// after the checks that keep the engine able to read it. The rules themselves are not judged: an admin may give a
    /// level, an item or a champion the game would not have given.
    /// </summary>
    public static class PokelolAdminEdits
    {
        /// <summary>
        /// The longest reason written in the journal.
        /// </summary>
        public const int MaxReason = 200;

        /// <summary>
        /// Run statuses.
        /// </summary>
        public static readonly IReadOnlySet<string> RunStatuses = new HashSet<string> { "starter", "active", "paused", "parked", "over", "abandoned" };

        /// <summary>
        /// Statuses of a run being played: one at most per player and queue.
        /// </summary>
        public static readonly IReadOnlySet<string> Playing = new HashSet<string> { "starter", "active", "paused" };

        /// <summary>
        /// Champion statuses.
        /// </summary>
        public static readonly IReadOnlySet<string> ChampionStatuses = new HashSet<string> { "alive", "dead", "gone", "traded", "stolen", "daycare" };

        private static readonly IReadOnlySet<string> AilmentKinds = PokelolRuleBook.Ailing.Values.ToHashSet();

        /// <summary>
        /// The fingerprint of a stored document. Not the run's `UpdatedOn`: a synchronisation writes an active run
        /// every few minutes even when no game came, and an edit would almost never get through.
        /// </summary>
        /// <param name="state">The document, as stored.</param>
        /// <returns>16 hexadecimal characters.</returns>
        public static string Revision(string state)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(state ?? string.Empty)))[..16];

        /// <summary>
        /// Checks an edited document against the stored one and settles what follows from it: the identity stays the
        /// stored run's, the counters cover the IDs given by hand, a run reopened has no end date, and the journal says
        /// an admin went through.
        /// </summary>
        /// <param name="stored">The run as stored.</param>
        /// <param name="edited">The document sent, settled in place.</param>
        /// <param name="reason">Why, for the journal.</param>
        /// <param name="now">Now (UTC).</param>
        /// <param name="trees">The catalog's rune trees: a rune page changed by the edit must be one League accepts.</param>
        /// <exception cref="PokelolEngineException">The document cannot be stored, with the reason in French.</exception>
        public static void Settle(PokelolRunState stored, PokelolRunState edited, string? reason, DateTime now, IReadOnlyList<DataDragonRuneTree>? trees = null)
        {
            edited.Id = stored.Id;
            edited.PlayerId = stored.PlayerId;
            edited.Number = stored.Number;
            edited.CreatedOn = stored.CreatedOn;

            if (edited.Mode != stored.Mode)
            {
                throw new PokelolEngineException("Le mode d’une run ne change pas : crée une autre run.");
            }

            if (edited.Version != stored.Version)
            {
                throw new PokelolEngineException("La version des règles ne se modifie pas ici : utilise la route de migration admin.");
            }

            if (!RunStatuses.Contains(edited.Status ?? string.Empty))
            {
                throw new PokelolEngineException($"Statut de run inconnu : {edited.Status}.");
            }

            if (edited.Rules is null)
            {
                throw new PokelolEngineException("Règles manquantes.");
            }

            reason = reason?.Trim();
            if (reason?.Length > MaxReason)
            {
                throw new PokelolEngineException($"La raison tient en {MaxReason} caractères.");
            }

            edited.Champions ??= new List<PokelolChampion>();
            edited.Team ??= new List<string>();
            edited.Pc ??= new List<string>();
            edited.Journal ??= new List<PokelolJournalEntry>();
            edited.Inventory ??= new Dictionary<string, int>();
            edited.Wheels ??= new List<PokelolWheel>();
            edited.Eggs ??= new List<PokelolEgg>();
            edited.Loot ??= new List<PokelolLootBox>();

            CheckChampions(edited);
            if (trees is not null && edited.Version >= PokelolEngine.RulesV2)
            {
                CheckRunePages(stored, edited, trees);
            }

            CheckPlaces(edited);
            SettleTheft(edited);
            SettleDaycare(edited);
            CheckWeather(edited);
            CheckJourney(edited);

            if (edited.Gold < 0 || edited.TeamChanges < 0 || edited.SlotsBought < 0 || edited.Inventory.Values.Any(x => x < 0))
            {
                throw new PokelolEngineException("L’or, les changements d’équipe et l’inventaire ne sont jamais négatifs.");
            }

            // Champions, wheels, eggs and chests share one counter: an ID typed by hand must not come back later.
            var ids = edited.Champions.Select(x => x.Uid).Concat(edited.Wheels.Select(x => x.Id)).Concat(edited.Eggs.Select(x => x.Id)).Concat(edited.Loot.Select(x => x.Id));
            edited.Seq = Math.Max(edited.Seq, ids.Select(IdNumber).DefaultIfEmpty(0).Max());
            edited.EventSeq = Math.Max(edited.EventSeq, edited.Journal.Select(x => x.Id).DefaultIfEmpty(0).Max());

            if (Playing.Contains(edited.Status!) || edited.Status == "parked")
            {
                edited.EndedOn = null;
            }
            else
            {
                edited.EndedOn ??= now;
            }

            edited.Journal.Add(new PokelolJournalEntry
            {
                Id = ++edited.EventSeq,
                On = now,
                Type = "admin",
                Text = string.IsNullOrEmpty(reason) ? "Run modifiée par un admin" : $"Run modifiée par un admin : {reason}",
            });
        }

        /// <summary>
        /// A run in the admin list.
        /// </summary>
        /// <param name="entity">The run, with its player.</param>
        /// <param name="hasUndo">Whether it holds an undo point.</param>
        /// <returns>The DTO.</returns>
        public static PokelolAdminRunDto Row(PokelolRun entity, bool hasUndo) => Fill(new PokelolAdminRunDto(), entity, hasUndo);

        /// <summary>
        /// A run with its document, as the editor reads it.
        /// </summary>
        /// <param name="entity">The run, with its player.</param>
        /// <param name="state">Its document.</param>
        /// <returns>The DTO.</returns>
        public static PokelolAdminRunDocumentDto Document(PokelolRun entity, PokelolRunState state)
        {
            var dto = Fill(new PokelolAdminRunDocumentDto(), entity, entity.UndoState is not null);
            dto.Revision = Revision(entity.State);
            dto.State = state;
            return dto;
        }

        private static T Fill<T>(T dto, PokelolRun entity, bool hasUndo)
            where T : PokelolAdminRunDto
        {
            dto.Id = entity.Id;
            dto.Player = PokelolRunViews.PlayerRef(entity.Player);
            dto.Number = entity.Number;
            dto.Mode = entity.Mode;
            dto.Status = entity.Status;
            dto.Survived = entity.Survived;
            dto.CreatedOn = entity.CreatedOn;
            dto.UpdatedOn = entity.UpdatedOn;
            dto.HasUndo = hasUndo;
            return dto;
        }

        // Only the pages the edit changes: a page recorded long ago (or by a former rule) is not judged again. A kit's
        // keystone may differ from its page's (a version 1 change of the keystone alone); the level 3 second page never
        // goes without its keystone, so changing that keystone alone has the page checked again.
        private static void CheckRunePages(PokelolRunState stored, PokelolRunState edited, IReadOnlyList<DataDragonRuneTree> trees)
        {
            var before = stored.Champions.Where(c => !string.IsNullOrEmpty(c.Uid)).GroupBy(c => c.Uid).ToDictionary(g => g.Key, g => g.First());
            foreach (var c in edited.Champions)
            {
                before.TryGetValue(c.Uid, out var old);
                var name = string.IsNullOrWhiteSpace(c.Nickname) ? c.Name : c.Nickname;
                foreach (var (kit, oldKit, label) in new[] { (c.Kit, old?.Kit, "page"), (c.Kit2, old?.Kit2, "page du 2e build") })
                {
                    var page = kit?.Page;
                    if (kit is null || page is null || SamePage(page, oldKit?.Page))
                    {
                        continue;
                    }

                    var problem = PokelolRunePages.Problem(page, trees);
                    if (problem is not null)
                    {
                        throw new PokelolEngineException($"{name}, {label} de runes : {problem}");
                    }

                    if (kit.Keystone != page.Keystone)
                    {
                        throw new PokelolEngineException($"{name} : la rune majeure du kit et celle de sa page de runes diffèrent.");
                    }
                }

                if (c.ExtraPage is not null && (!SamePage(c.ExtraPage, old?.ExtraPage) || c.ExtraKeystone != old?.ExtraKeystone))
                {
                    var problem = PokelolRunePages.Problem(c.ExtraPage, trees);
                    if (problem is not null)
                    {
                        throw new PokelolEngineException($"{name}, 2e page de runes : {problem}");
                    }

                    if (c.ExtraKeystone != c.ExtraPage.Keystone)
                    {
                        throw new PokelolEngineException($"{name} : la 2e rune majeure et celle de la 2e page de runes diffèrent.");
                    }
                }
            }
        }

        private static bool SamePage(PokelolRunePage page, PokelolRunePage? other)
            => other is not null && page.Keystone == other.Keystone && page.Primary == other.Primary && page.Sub == other.Sub
                && page.Perks.SequenceEqual(other.Perks) && page.Shards.SequenceEqual(other.Shards);

        private static void CheckChampions(PokelolRunState run)
        {
            var uids = new HashSet<string>();
            var maxLevel = Math.Max(run.Rules.MaxLevel, 1);
            foreach (var c in run.Champions)
            {
                if (string.IsNullOrWhiteSpace(c.Uid) || !uids.Add(c.Uid))
                {
                    throw new PokelolEngineException("Chaque champion a un identifiant (uid) qui n’appartient qu’à lui.");
                }

                var name = string.IsNullOrWhiteSpace(c.Nickname) ? c.Name : c.Nickname;
                if (string.IsNullOrWhiteSpace(c.Key) || !int.TryParse(c.Key, out _) || string.IsNullOrWhiteSpace(c.ChampionId))
                {
                    throw new PokelolEngineException($"{name} ({c.Uid}) : la clé et l’identifiant Data Dragon du champion sont requis.");
                }

                if (!ChampionStatuses.Contains(c.Status ?? string.Empty))
                {
                    throw new PokelolEngineException($"{name} : statut inconnu ({c.Status}).");
                }

                if (c.Level < 1 || c.Level > maxLevel)
                {
                    throw new PokelolEngineException($"{name} : niveau hors limites (1 à {maxLevel}).");
                }

                if (c.HalfLevel && c.Level == maxLevel)
                {
                    throw new PokelolEngineException($"{name} : pas de demi-niveau au niveau maximum.");
                }

                if (c.Affinity < 0 || c.RestLeft < 0 || c.Idle < 0 || c.PcIdle < 0)
                {
                    throw new PokelolEngineException($"{name} : affinité, repos et inactivité ne sont jamais négatifs.");
                }

                if (run.Version >= PokelolEngine.RulesV6)
                {
                    var maxHp = PokelolEngine.MaxHp(run, c);
                    c.Hp ??= maxHp;
                    if (c.Hp < (c.Status == "alive" ? 1 : 0) || c.Hp > maxHp)
                    {
                        throw new PokelolEngineException($"{name} : PV hors limites (1 à {maxHp}, 0 pour un mort).");
                    }
                }

                if (c.Ailment is not null && (c.Ailment.Left < 1 || !AilmentKinds.Contains(c.Ailment.Kind)))
                {
                    throw new PokelolEngineException($"{name} : statut de santé inconnu ou déjà passé.");
                }

                if (c.Kit is null)
                {
                    throw new PokelolEngineException($"{name} n’a pas de kit.");
                }
            }
        }

        // A weather by hand is one the engine knows, with games left; a run before rules version 6 has none.
        private static void CheckWeather(PokelolRunState run)
        {
            if (run.Weather is { } sky && (run.Version < PokelolEngine.RulesV6 || sky.Left < 1 || !PokelolRuleBook.Weathers.ContainsKey(sky.Kind)))
            {
                throw new PokelolEngineException("Météo inconnue, déjà passée ou absente des règles de cette run (weather).");
            }
        }

        // A held item, a path, a crossroads or a merchant by hand is one the engine knows.
        private static void CheckJourney(PokelolRunState run)
        {
            bool Known(string kind) => PokelolEngine.Paths.Any(p => p.Kind == kind);
            var holder = run.Champions.FirstOrDefault(c => c.Held is not null && (c.Status is "dead" or "gone" or "traded" || PokelolEngine.HeldItems.All(i => i.Id != c.Held.Id)));
            if (holder is not null)
            {
                throw new PokelolEngineException($"{holder.Name} : objet tenu inconnu, ou champion qui n’est plus là pour le tenir (held).");
            }

            if (run.Path is { } path && (path.Left < 1 || !Known(path.Kind)))
            {
                throw new PokelolEngineException("Chemin inconnu ou déjà terminé (path).");
            }

            if (run.Crossroads is { } crossroads && (crossroads.Paths.Count == 0 || !crossroads.Paths.All(Known)))
            {
                throw new PokelolEngineException("Carrefour sans chemin connu (crossroads).");
            }

            if (run.Merchant is { } merchant && (merchant.Left < 1 || merchant.Offers.Any(o => o.Price < 0 || !PokelolEngine.Sells(o.Item))))
            {
                throw new PokelolEngineException("Marchand déjà parti, ou article inconnu (merchant).");
            }
        }

        // The champions stolen and Team Rocket's theft go together: one taken back by hand leaves the theft, which ends with
        // the last one; a champion cannot be stolen without a theft, nothing would bring it back.
        private static void SettleTheft(PokelolRunState run)
        {
            var stolen = run.Champions.Where(c => c.Status == "stolen").Select(c => c.Uid).ToList();
            if (stolen.Any(uid => run.Rocket is null || !run.Team.Contains(uid)))
            {
                throw new PokelolEngineException("Un champion « volé » reste dans l’équipe, pendant une attaque de la Team Rocket (rocket) en cours.");
            }

            if (run.Rocket is not null)
            {
                run.Rocket = stolen.Count == 0 ? null : run.Rocket;
                run.Rocket?.Uids = stolen;
            }
        }

        // The same for the champions left at the daycare: taken back by hand, both, the stay and its egg are dropped.
        private static void SettleDaycare(PokelolRunState run)
        {
            var kept = run.Champions.Where(c => c.Status == "daycare").Select(c => c.Uid).ToList();
            if (kept.Any(uid => run.Daycare?.Egg is null || run.Daycare.Left < 1 || !run.Team.Contains(uid)))
            {
                throw new PokelolEngineException("Un champion « à la Pension » reste dans l’équipe, pendant un séjour (daycare) en cours.");
            }

            if (run.Daycare?.Egg is not null)
            {
                run.Daycare = kept.Count == 0 ? null : run.Daycare;
                run.Daycare?.Uids = kept;
            }
        }

        private static void CheckPlaces(PokelolRunState run)
        {
            var uids = run.Champions.Select(x => x.Uid).ToHashSet();
            var unknown = run.Team.Concat(run.Pc).FirstOrDefault(x => !uids.Contains(x));
            if (unknown is not null)
            {
                throw new PokelolEngineException($"L’équipe ou le PC cite un champion absent de la run : {unknown}.");
            }

            if (run.Team.Distinct().Count() != run.Team.Count || run.Pc.Distinct().Count() != run.Pc.Count)
            {
                throw new PokelolEngineException("Un champion apparaît deux fois dans l’équipe ou au PC.");
            }

            if (run.Team.Intersect(run.Pc).Any())
            {
                throw new PokelolEngineException("Un champion ne peut pas être à la fois dans l’équipe et au PC.");
            }

            if (run.Team.Count > PokelolEngine.TeamSize(run))
            {
                throw new PokelolEngineException($"L’équipe dépasse ses {PokelolEngine.TeamSize(run)} places.");
            }
        }

        // "c12" → 12; anything without a number counts for nothing.
        private static int IdNumber(string? id)
            => int.TryParse(new string((id ?? string.Empty).SkipWhile(x => !char.IsDigit(x)).ToArray()), out var n) ? n : 0;
    }
}
