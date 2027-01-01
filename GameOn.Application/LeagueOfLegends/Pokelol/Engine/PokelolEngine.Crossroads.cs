// <copyright file="PokelolEngine.Crossroads.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <content>
    /// The crossroads (rules version 6): from time to time the road splits in two, and the path chosen before the next game
    /// lasts three games. Without a choice the team keeps to the main road.
    /// </content>
    public static partial class PokelolEngine
    {
        /// <summary>
        /// How many games that count a path lasts.
        /// </summary>
        public const int PathGames = 3;

        /// <summary>
        /// The paths a crossroads may lead to.
        /// </summary>
        public static readonly IReadOnlyList<PokelolPathInfo> Paths = new List<PokelolPathInfo>
        {
            new PokelolPathInfo { Kind = "center", Name = "Vers le Centre", Text = "Trois monstres gardent la route, un par game, chacun avec son défi. Un défi raté coûte des PV au champion joué, même en cas de victoire. Au bout : toute l’équipe est soignée." },
            new PokelolPathInfo { Kind = "cave", Name = "La Grotte", Text = "L’orage gronde pendant les 3 games. Au bout : un objet à tenir." },
            new PokelolPathInfo { Kind = "grass", Name = "Les Hautes herbes", Text = $"Ta prochaine game est une game de capture. Pendant les 3 games, chaque mort a {GrassCriticalChance} % de chance d’être un coup critique." },
            new PokelolPathInfo { Kind = "town", Name = "La Ville", Text = "La Team Rocket rôde : trois fois plus de risques de vol pendant les 3 games. Au bout : le marchand." },
            new PokelolPathInfo { Kind = "dojo", Name = "Le Dojo", Text = "Un vieux maître d’Ionia entraîne l’équipe : une demi-barre d’expérience de plus par victoire. Il refuse les remèdes : aucun objet de soin pendant les 3 games." },
        };

        // A crossroads comes this many games that count after the last path, drawn between the two.
        private const int CrossroadsMin = 6;
        private const int CrossroadsMax = 9;

        // How many games at least separate the Pokémon Center a path leads to from the last one.
        private const int CenterTruce = 8;

        private const int GrassCriticalChance = 20;
        private const int TownRocketFactor = 3;

        // The wild monsters on the way to the Pokémon Center, in order, with what missing their challenge costs.
        private static readonly (string Monster, int Hp)[] Monsters = { ("gromp", 6), ("wolves", 9), ("krugs", 12) };

        // Their challenges: within reach of every role, and of a game lost.
        private static readonly (string Type, int N, string Label)[] TrialKinds =
        {
            ("deaths", 6, "Meurs 6 fois au maximum"),
            ("kp", 50, "Participe à la moitié des kills de ton équipe"),
            ("takedowns", 8, "Participe à 8 kills"),
            ("structure", 1, "Participe à un dragon, un héraut, un baron ou une tour"),
            ("vision", 12, "Atteins 12 de score de vision"),
        };

        /// <summary>
        /// In how many games that count the team reaches the next crossroads.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>1 when the next game leads to it; null while one is open or a path followed, and before rules version 6.</returns>
        public static int? CrossroadsIn(PokelolRunState run)
            => run.Version < RulesV6 || run.Crossroads is not null || run.Path is not null ? null : Math.Max(1, CrossroadsWait(run));

        /// <summary>
        /// Takes one of the two paths of the crossroads reached, or neither.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="kind">The path, null to stay on the road: both are then closed.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome TakePath(PokelolRunState run, string? kind, DateTime now)
        {
            if (!IsLive(run) || run.Crossroads is not { } crossroads)
            {
                return Fail<PokelolOutcome>("Il n’y a pas de carrefour ici.");
            }

            if (kind is null)
            {
                StayOnRoad(run, "Au carrefour, l’équipe reste sur la route", now);
                return new PokelolOutcome { Toasts = { Toast("info", "Chemins fermés", "L’équipe reste sur la route.") } };
            }

            if (!crossroads.Paths.Contains(kind))
            {
                Fail("Ce chemin ne part pas de ce carrefour.");
            }

            var path = Paths.First(p => p.Kind == kind);
            run.Crossroads = null;
            run.Path = new PokelolPath { Kind = kind, On = now, Left = PathGames, Trials = kind == "center" ? crossroads.Trials : new List<PokelolTrial>() };
            Log(run, "crossroads", $"Au carrefour, l’équipe prend : {path.Name}", now);
            var outcome = new PokelolOutcome { Toasts = { Toast("info", path.Name, path.Text) } };
            if (kind == "cave")
            {
                run.Weather = CaveStorm(run.Path);
            }
            else if (kind == "grass")
            {
                OpenRound(run, null, outcome.Toasts, now, "Les Hautes herbes : la prochaine game est une game de capture");
                PlanNextEvent(run);
            }

            return outcome;
        }

        private static int CrossroadsWait(PokelolRunState run) => GamesLeft(run, "crossroads", CrossroadsMin, CrossroadsMax, run.LastCrossroads);

        // The storm of the cave lasts as long as the path.
        private static PokelolWeather CaveStorm(PokelolPath path) => new PokelolWeather { Kind = "storm", Left = path.Left, On = path.On };

        // Whether a game is played on the path taken: one launched before the choice is not.
        private static PokelolPath? PathOf(PokelolRunState run, PokelolNormalizedGame g) => run.Path is { } path && LaunchedOn(g) >= path.On ? path : null;

        // Left without a choice, the crossroads is passed with the first game launched since.
        private static void PassCrossroads(PokelolRunState run, PokelolNormalizedGame g, int gameNo, DateTime now)
        {
            if (run.Crossroads is { } crossroads && Follows(g, crossroads.On))
            {
                StayOnRoad(run, "Carrefour passé sans choisir : l’équipe reste sur la route", now, gameNo);
            }
        }

        private static void StayOnRoad(PokelolRunState run, string told, DateTime now, int? gameNo = null)
        {
            run.Crossroads = null;
            run.LastCrossroads = run.ValidGames;
            Log(run, "crossroads", told, now, gameNo);
        }

        // The wild monster of this game on the way to the Pokémon Center, and whether its challenge is met. Off the team nobody
        // is there to be hurt: the monster lets the team go.
        private static PokelolTrial? MeetMonster(PokelolPath? path, PokelolNormalizedGame g)
        {
            if (path?.Trials.ElementAtOrDefault(PathGames - path.Left) is not { } trial)
            {
                return null;
            }

            trial.Done = trial.Type switch
            {
                "deaths" => g.Me.Deaths <= trial.N,
                "kp" => g.Me.KillParticipation >= trial.N,
                "takedowns" => g.Me.Kills + g.Me.Assists >= trial.N,
                "structure" => g.Me.Objectives is null || g.Me.Objectives >= trial.N,
                _ => g.Me.Vision >= trial.N,
            };
            return trial;
        }

        // After a game that counts: one game less on the path, what stands at its end, then the next crossroads once it is due.
        private static void WalkPath(PokelolRunState run, PokelolGameRecord rec, PokelolPath? path, DateTime now, List<PokelolToast> toasts)
        {
            if (path is not null && --path.Left <= 0)
            {
                run.Path = null;
                run.LastCrossroads = run.ValidGames;
                switch (path.Kind)
                {
                    case "center":
                        ReachCenter(run, rec, now, toasts);
                        break;
                    case "cave":
                        // The sky turns with the end of the cave (TurnWeather).
                        run.Weather = new PokelolWeather { Kind = "storm", Left = 1, On = path.On };
                        FindHeldItem(run, rec, now, toasts);
                        break;
                    case "town":
                        MeetMerchant(run, rec, now, toasts);
                        break;
                    default:
                        Log(run, "crossroads", $"{Paths.First(p => p.Kind == path.Kind).Name} : le chemin rejoint la route", now, rec.No);
                        break;
                }
            }

            if (run.Version < RulesV6 || !IsLive(run) || run.Path is not null || run.Crossroads is not null || CrossroadsWait(run) > 0)
            {
                return;
            }

            double Roll(string what) => PokelolRandom.Hash01($"crossroads-{what}:{run.Id}:{run.ValidGames}");
            var open = Paths.Select(p => p.Kind).Where(kind => kind switch
            {
                "center" => run.ValidGames + PathGames - run.LastCenter >= CenterTruce && CenterWait(run) > PathGames,
                "cave" => FreeHeldItems(run).Any(),
                "town" => run.Merchant is null,
                _ => true,
            });
            run.Crossroads = new PokelolCrossroads { On = now, Paths = open.OrderBy(Roll).Take(2).ToList() };
            if (run.Crossroads.Paths.Contains("center"))
            {
                run.Crossroads.Trials = TrialKinds
                    .OrderBy(x => Roll(x.Type))
                    .Zip(Monsters, (trial, monster) => new PokelolTrial { Monster = monster.Monster, Hp = monster.Hp, Type = trial.Type, N = trial.N, Label = trial.Label })
                    .ToList();
            }

            rec.Arrives.Add("crossroads");
            rec.Fork = run.Crossroads.Paths;
            var names = string.Join(" ou ", run.Crossroads.Paths.Select(kind => Paths.First(p => p.Kind == kind).Name));
            Log(run, "crossroads", $"Un carrefour : {names}", now, rec.No);
            toasts.Add(Toast("capture", "Un carrefour !", $"{names} : choisis avant ta prochaine game."));
        }
    }
}
