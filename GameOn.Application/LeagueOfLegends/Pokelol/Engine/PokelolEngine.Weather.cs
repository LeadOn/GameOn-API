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

        // Under the fog a game is played in autofill. Only a game the client is sure was not loses its rewards: without the
        // desktop app, or without its answer, the player is trusted.
        private static bool IgnoredFog(PokelolGameRecord rec) => rec.Weather == "fog" && rec.Autofill == false;

        // The rain puts out the burns and the sun thaws, in the whole team, before each game under them: what the last
        // one brings stays.
        private static void WeatherCures(PokelolRunState run, int gameNo, DateTime now)
        {
            var kind = run.Weather?.Kind switch { "rain" => "burn", "sun" => "freeze", _ => null };
            foreach (var c in TeamChamps(run).Where(c => kind is not null && c.Status == "alive" && c.Ailment?.Kind == kind))
            {
                c.Ailment = null;
                Log(run, "ailment", kind == "burn" ? $"La pluie éteint la brûlure de {Short(c)}" : $"Le soleil dégèle {Short(c)}", now, gameNo, c.Uid);
            }
        }

        // One weather per game, turning only between two games: it goes on, or the next is drawn, the same or another; a clear
        // sky most of the time. None comes before a game that already is something: a capture, an objective, a double XP or
        // the one that follows a theft.
        private static void TurnWeather(PokelolRunState run, PokelolGameRecord rec, DateTime now, List<PokelolToast> toasts)
        {
            if (run.Weather is { } sky && (rec.Weather is null || --sky.Left > 0))
            {
                WeatherCures(run, rec.No, now);
                return;
            }

            var ended = run.Weather?.Kind;
            run.Weather = DrawWeather(run, rec, now);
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

        private static PokelolWeather? DrawWeather(PokelolRunState run, PokelolGameRecord rec, DateTime now)
        {
            if (run.Version < RulesV6 || !IsLive(run) || run.NextEvent is not null || rec.Rocket == "theft")
            {
                return null;
            }

            var roll = PokelolRandom.Hash01($"weather:{run.Id}:{run.ValidGames}") * 100;
            foreach (var kind in PokelolRuleBook.Weathers.Keys)
            {
                roll -= run.Rules.WeatherChances.GetValueOrDefault(kind);
                if (roll < 0)
                {
                    return new PokelolWeather { Kind = kind, Left = Between(1, WeatherGames, $"weather-length:{run.Id}:{run.ValidGames}"), On = now };
                }
            }

            return null;
        }
    }
}
