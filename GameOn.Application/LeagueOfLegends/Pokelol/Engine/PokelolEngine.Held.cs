// <copyright file="PokelolEngine.Held.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <content>
    /// The items a champion holds and the travelling merchant who sells some (rules version 6).
    /// </content>
    public static partial class PokelolEngine
    {
        /// <summary>
        /// How many games that count a champion keeps the item it was given before it may be taken back.
        /// </summary>
        public const int HeldGames = 3;

        /// <summary>
        /// The items a champion may hold: one of each in a run at a time, never in the shop nor in a chest. Their price is the
        /// merchant's.
        /// </summary>
        public static readonly IReadOnlyList<PokelolShopItem> HeldItems = new List<PokelolShopItem>
        {
            Holdable("leftovers", "Restes", 450, $"+{LeftoversHp} PV après chaque game jouée."),
            Holdable("focusBand", "Ceinture Force", 400, "Un coup fatal le laisse à 1 PV, puis elle se casse."),
            Holdable("assaultVest", "Veste de Combat", 500, "20 % de PV perdus en moins dans une défaite."),
            Holdable("brightPowder", "Poudre Claire", 400, $"Chaque mort a {PowderDodgeChance} % de chance d’être esquivée."),
            Holdable("expShare", "Multi Exp", 450, "À chaque victoire, le champion du PC au plus bas niveau gagne une demi-barre d’expérience."),
            Holdable("amuletCoin", "Pièce Rune", 300, $"+{AmuletGold} or par victoire."),
            Holdable("sootheBell", "Grelot Zen", 300, "Il perd deux fois moins d’affinité quand il ne joue pas."),
            Holdable("scopeLens", "Lentille Scope", 500, "Ses chances de capture par kill sont doublées."),
        };

        private const int LeftoversHp = 4;
        private const int AmuletGold = 20;
        private const int PowderDodgeChance = 15;
        private const double VestFactor = 0.8;

        // How many games that count the merchant stays.
        private const int MerchantStay = 3;
        private const double MerchantDiscount = 0.7;

        // What the merchant sells beside a held item: an item of the shop for less, and one otherwise only found in chests.
        private static readonly string[] Discounted = { "potion", "fullRestore", "candy", "treat", "bond", "obey", "teamTicket", "reroll" };
        private static readonly (string Item, int Price)[] FromChests = { ("pcKey", 300), ("ball", 400), ("lure", 500) };

        /// <summary>
        /// In how many games that count the team meets the travelling merchant: he waits at the end of the way to the town.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>1 when the next game leads to him; null while he is there and before rules version 6.</returns>
        public static int? MerchantIn(PokelolRunState run)
            => run.Version < RulesV6 || run.Merchant is not null ? null : run.Path is { Kind: "town" } town ? town.Left : Math.Max(1, MerchantWait(run));

        /// <summary>
        /// The item a champion held when a game started: one given while it was going on only works from the next.
        /// </summary>
        /// <param name="c">Champion.</param>
        /// <param name="launchedOn">When the game started.</param>
        /// <returns>The item, or null.</returns>
        public static string? HeldIn(PokelolChampion? c, DateTime launchedOn) => c?.Held is { } held && held.On <= launchedOn ? held.Id : null;

        /// <summary>
        /// Gives a champion of the team an item to hold, in exchange for the one it has, when that one may be taken back.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">Champion UID.</param>
        /// <param name="itemId">The item; null takes the one it has back to the bag.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome HoldItem(PokelolRunState run, string uid, string? itemId, DateTime now)
        {
            if (!IsLive(run))
            {
                Fail("La run n’est pas en cours.");
            }

            var c = GetChamp(run, uid) ?? Fail<PokelolChampion>("Champion introuvable.");
            NotAway(c);
            var item = itemId is null ? null : HeldItems.FirstOrDefault(i => i.Id == itemId) ?? Fail<PokelolShopItem>("Cet objet ne se tient pas.");
            if (item is not null && (c.Status != "alive" || !run.Team.Contains(uid)))
            {
                Fail("Un objet se confie à un champion de l’équipe.");
            }

            if (item is not null && Count(run.Inventory, item.Id) < 1)
            {
                Fail("Tu n’as pas cet objet.");
            }

            if (item is null && c.Held is null)
            {
                Fail($"{Short(c)} ne tient rien.");
            }

            if (c.Held is { } held)
            {
                var wait = held.Since + HeldGames - run.ValidGames;
                if (wait > 0)
                {
                    Fail($"{Short(c)} garde son objet encore {wait} game{Plural(wait)}.");
                }

                DropHeld(run, c);
            }

            if (item is null)
            {
                Log(run, "held", $"{Short(c)} rend son objet", now, champ: uid);
                return new PokelolOutcome { Toasts = { Toast("info", "Objet rangé", "Il est de retour dans ton sac.", c.ChampionId) } };
            }

            run.Inventory[item.Id]--;
            c.Held = new PokelolHeldItem { Id = item.Id, Since = run.ValidGames, On = now };
            Log(run, "held", $"{Short(c)} tient : {item.Name}", now, champ: uid);
            return new PokelolOutcome { Toasts = { Toast("info", $"{Short(c)} tient : {item.Name}", item.Description, c.ChampionId) } };
        }

        /// <summary>
        /// Buys the one article the merchant lets go: he leaves once it is sold.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="itemId">The item.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome BuyFromMerchant(PokelolRunState run, string itemId, DateTime now)
        {
            if (!IsLive(run) || run.Merchant is not { } merchant)
            {
                return Fail<PokelolOutcome>("Le marchand n’est pas là.");
            }

            var offer = merchant.Offers.FirstOrDefault(o => o.Item == itemId) ?? Fail<PokelolOffer>("Le marchand ne vend pas cet objet.");
            if (run.Gold < offer.Price)
            {
                Fail("Pas assez d’or.");
            }

            run.Gold -= offer.Price;
            run.Merchant = null;
            var outcome = new PokelolOutcome();
            if (itemId == "teamTicket")
            {
                GiveTeamChanges(run, 1, now);
            }
            else
            {
                run.Inventory[itemId] = Count(run.Inventory, itemId) + 1;
            }

            Log(run, "merchant", $"Acheté au marchand : {ItemName(itemId)} ({offer.Price} or)", now);
            outcome.Toasts.Add(Toast("loot", ItemName(itemId), "« Un excellent choix. » Le marchand reprend la route."));
            return outcome;
        }

        /// <summary>
        /// Whether the merchant may sell an item.
        /// </summary>
        /// <param name="itemId">The item.</param>
        /// <returns>True when he may.</returns>
        public static bool Sells(string itemId) => Discounted.Contains(itemId) || FromChests.Any(x => x.Item == itemId) || HeldItems.Any(i => i.Id == itemId);

        private static PokelolShopItem Holdable(string id, string name, int price, string description)
            => new PokelolShopItem { Id = id, Category = "held", Name = name, Price = price, Description = description, Target = "hold", Rarity = "epic", MinVersion = RulesV6 };

        // The held items nobody in the run has, in the bag or on a champion.
        private static IEnumerable<PokelolShopItem> FreeHeldItems(PokelolRunState run)
            => HeldItems.Where(i => Count(run.Inventory, i.Id) == 0 && !run.Champions.Any(c => c.Held?.Id == i.Id));

        // Back to the bag.
        private static void DropHeld(PokelolRunState run, PokelolChampion c)
        {
            if (c.Held is { } held)
            {
                run.Inventory[held.Id] = Count(run.Inventory, held.Id) + 1;
                c.Held = null;
            }
        }

        private static PokelolShopItem? DrawHeldItem(PokelolRunState run)
            => FreeHeldItems(run).MinBy(i => PokelolRandom.Hash01($"held:{run.Id}:{run.ValidGames}:{i.Id}"));

        // At the end of the cave. The crossroads does not lead there when nothing is left to find.
        private static void FindHeldItem(PokelolRunState run, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            if (DrawHeldItem(run) is not { } item)
            {
                return;
            }

            run.Inventory[item.Id] = 1;
            Log(run, "held", $"Au fond de la Grotte : {item.Name}", now, rec.No);
            toasts.Add(Toast("loot", $"Trouvé : {item.Name}", $"{item.Description} À confier à un champion de l’équipe."));
        }

        private static int MerchantWait(PokelolRunState run) => GamesLeft(run, "merchant", run.Rules.MerchantMin, run.Rules.MerchantMax, run.LastMerchant);

        // After a game that counts: the merchant leaves once his stay is over, or arrives when he is due, or at the end of the way to
        // the town (`path`, the one the game was played on), where he waits for a team on its way.
        private static void MerchantPasses(PokelolRunState run, PokelolGameRecord rec, PokelolPath? path, DateTime launchedOn, DateTime now, List<PokelolToast> toasts)
        {
            if (run.Merchant is { } merchant && launchedOn >= merchant.On && --merchant.Left <= 0)
            {
                run.Merchant = null;
                Log(run, "merchant", "Le marchand reprend la route", now, rec.No);
            }

            var due = path is { Kind: "town", Left: <= 0 } || (run.Path?.Kind != "town" && MerchantWait(run) <= 0);
            if (run.Version >= RulesV6 && IsLive(run) && run.Merchant is null && due)
            {
                MeetMerchant(run, rec, now, toasts);
            }
        }

        private static void MeetMerchant(PokelolRunState run, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            T Draw<T>(string what, IReadOnlyList<T> from) => from[(int)(PokelolRandom.Hash01($"merchant-{what}:{run.Id}:{run.ValidGames}") * from.Count)];
            var offers = new List<PokelolOffer>();
            if (DrawHeldItem(run) is { } held)
            {
                offers.Add(new PokelolOffer { Item = held.Id, Price = PokelolRuleBook.PriceOf(run.Rules, held) });
            }

            var cheap = PokelolRuleBook.ShopItems.First(i => i.Id == Draw("shop", Discounted));
            var full = PokelolRuleBook.PriceOf(run.Rules, cheap);
            offers.Add(new PokelolOffer { Item = cheap.Id, Price = (int)Math.Round(full * MerchantDiscount), FullPrice = full });
            var (rare, price) = Draw("chest", FromChests);
            offers.Add(new PokelolOffer { Item = rare, Price = price });

            run.LastMerchant = run.ValidGames;
            run.Merchant = new PokelolMerchant { On = now, Left = MerchantStay, Offers = offers };
            rec.Arrives.Add("merchant");
            Log(run, "merchant", $"Un marchand ambulant : {string.Join(", ", offers.Select(o => ItemName(o.Item)))}", now, rec.No);
            toasts.Add(Toast("loot", "Un marchand ambulant !", $"Il reste {MerchantStay} games et ne vend qu’un seul article."));
        }

        // A champion of the PC learns from a win of the one who holds the Multi Exp: the one with the lowest level.
        private static void ShareExperience(PokelolRunState run, PokelolGameRecord rec, DateTime now)
        {
            var pupil = rec.Held == "expShare" ? PcChamps(run).Where(c => c.Status == "alive" && c.Level < run.Rules.MaxLevel).MinBy(c => c.Level) : null;
            if (pupil is not null)
            {
                Learn(run, pupil, 1, now, rec.No);
                Log(run, "held", $"Multi Exp : {Short(pupil)} apprend au PC (+½ barre d’expérience)", now, rec.No, pupil.Uid);
            }
        }
    }
}
