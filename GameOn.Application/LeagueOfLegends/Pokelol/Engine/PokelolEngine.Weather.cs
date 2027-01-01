// <copyright file="PokelolEngine.Weather.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <content>
    /// The weather (rules version 6): drawn at random after a game, announced before the next one, in effect while it lasts.
    /// </content>
    public static partial class PokelolEngine
    {
        // A weather lasts one game to this many, drawn: what it does decides how rare it is, not how long it stays.
        private const int WeatherGames = 3;

        // The weathers a run is never long without: one of them comes back at the latest on the 3rd to the 5th game after the last,
        // drawn. The others only come in between.
        private static readonly string[] CommonWeathers = { "sun", "rain", "fog" };

        /// <summary>
        /// The weather over the next games, and what it does.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>The weather; null under a clear sky, or once the run is over.</returns>
        public static PokelolWeatherDto? Weather(PokelolRunState run)
        {
            if (run.Weather is not { } sky || !IsLive(run))
            {
                return null;
            }

            return new PokelolWeatherDto { Kind = sky.Kind, Left = sky.Left, Effect = PokelolRuleBook.Weathers[sky.Kind].Effect };
        }

        /// <summary>
        /// The weather a game is played under: the storm of a cave chosen while the game was going on waits for the next one.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="launchedOn">When the game started.</param>
        /// <returns>The weather; null under a clear sky.</returns>
        public static PokelolWeather? SkyOf(PokelolRunState run, DateTime launchedOn)
            => run.Path is { Kind: "cave" } cave && launchedOn < cave.On ? cave.SkyBefore : run.Weather;

        // Under the fog a game is played in autofill. Only a game the client is sure was not loses its rewards: without the
        // desktop app, without its answer, or launched before the fog was announced, the player is trusted.
        private static bool IgnoredFog(PokelolGameRecord rec) => rec.Weather == "fog" && rec.Autofill == false;

        // What nobody can catch in a game played under a weather: no frost in the sun, no fire in the rain nor in the snow.
        private static string? WardedOff(string? weather) => weather switch
        {
            "sun" => "freeze",
            "rain" or "snow" => "burn",
            _ => null,
        };

        // The rain puts out the burns and the sun thaws, in the whole team, before each game under them.
        private static void WeatherCures(PokelolRunState run, int gameNo, DateTime now)
        {
            var kind = run.Weather?.Kind switch { "rain" => "burn", "sun" => "freeze", _ => null };
            foreach (var c in TeamChamps(run).Where(c => kind is not null && c.Status == "alive" && c.Ailment?.Kind == kind))
            {
                c.Ailment = null;
                Log(run, "ailment", kind == "burn" ? $"La pluie éteint la brûlure de {Short(c)}" : $"Le soleil dégèle {Short(c)}", now, gameNo, c.Uid);
            }
        }

        // One weather per game, turning only between two games: it goes on, or the next is drawn, the same or another. It
        // covers the next game whatever it is worth, a capture or an objective included.
        // The storm of the cave stays until its end.
        private static void TurnWeather(PokelolRunState run, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            if (run.Path is { Kind: "cave" } cave)
            {
                run.Weather = CaveStorm(cave);
                return;
            }

            if (run.Weather is { } sky && --sky.Left > 0)
            {
                WeatherCures(run, rec.No, now);
                return;
            }

            var ended = run.Weather?.Kind;
            run.Weather = DrawWeather(run, now);
            if (run.Weather is { Kind: var kind })
            {
                var (name, effect) = PokelolRuleBook.Weathers[kind];
                Log(run, "weather", $"{name} : {effect}", now, rec.No);
                toasts.Add(Toast(kind is "sun" or "rain" ? "info" : "warn", name, effect));
                WeatherCures(run, rec.No, now);
            }
            else if (ended is not null)
            {
                Log(run, "weather", $"{PokelolRuleBook.Weathers[ended].Name} : le ciel se dégage", now, rec.No);
            }
        }

        private static PokelolWeather? DrawWeather(PokelolRunState run, DateTime now)
        {
            if (run.Version < RulesV6 || !IsLive(run))
            {
                return null;
            }

            int Chance(string kind) => run.Rules.WeatherChances.GetValueOrDefault(kind);

            // How many games are left before a common weather must be there: 1, the next one. Never when the rules give them no chance.
            var common = CommonWeathers.Sum(Chance);
            var since = run.Games.Where(g => g.Valid).Reverse().TakeWhile(g => !CommonWeathers.Contains(g.Weather)).Count();
            var left = common > 0 ? Between(3, 5, $"weather-wait:{run.Id}:{run.ValidGames - since}") - since : int.MaxValue;
            var forced = left <= 1;

            var roll = PokelolRandom.Hash01($"weather:{run.Id}:{run.ValidGames}") * (forced ? common : 100);
            var drawn = PokelolRuleBook.Weathers.Keys.Where(kind => !forced || CommonWeathers.Contains(kind)).FirstOrDefault(kind => (roll -= Chance(kind)) < 0);
            if (drawn is null)
            {
                return null;
            }

            // A rare one leaves in time for the common one that is due.
            var games = Between(1, WeatherGames, $"weather-length:{run.Id}:{run.ValidGames}");
            return new PokelolWeather { Kind = drawn, Left = CommonWeathers.Contains(drawn) ? games : Math.Min(games, left - 1), On = now };
        }
    }
}
