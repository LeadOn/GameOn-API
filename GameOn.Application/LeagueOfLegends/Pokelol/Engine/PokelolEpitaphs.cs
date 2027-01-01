// <copyright file="PokelolEpitaphs.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <summary>
    /// What a champion's grave says: the rarest thing it lived in the run, then how it ended. Everything comes from what the run
    /// recorded, nothing is made up; a champion has no gender here.
    /// </summary>
    public static class PokelolEpitaphs
    {
        private static readonly string[] Numbers = { "zéro", "une", "deux", "trois", "quatre", "cinq", "six", "sept", "huit", "neuf", "dix" };

        /// <summary>
        /// Writes the epitaph of a champion that has just been lost.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="c">Champion, its death recorded.</param>
        /// <returns>Two short sentences.</returns>
        public static string Write(PokelolRunState run, PokelolChampion c)
        {
            var last = run.Games.LastOrDefault(g => g.No == c.DeathGame);
            return $"{Rarest(Lives(c))} {Rarest(Ends(run, c, last))}";
        }

        private static string Rarest(IEnumerable<(int Rarity, string Text)> facts) => facts.MaxBy(x => x.Rarity).Text;

        private static IEnumerable<(int Rarity, string Text)> Lives(PokelolChampion c)
        {
            var s = c.Stats;
            var played = Games(s.Games);
            yield return (10, s.Games > 0 ? $"{Capital(played)}, {s.Kills} kill{Plural(s.Kills)}, {s.Deaths} mort{Plural(s.Deaths)}." : "Pas une seule game au compteur.");
            if (c.Shiny)
            {
                yield return (95, s.Games > 0 ? $"Un shiny, {played}, et de la lumière jusqu’au bout." : "Un shiny qui n’aura jamais brillé.");
            }

            if (ShortLived(c))
            {
                yield return (92, $"Capture en game {c.ObtainedGame}, tombe en game {c.DeathGame}.");
            }

            if (c.Revived > 0)
            {
                yield return (88, c.Revived > 1 ? $"{Capital(Word(c.Revived))} Rappels dans une seule vie." : "Un Rappel avait déjà changé la fin une fois.");
            }

            if (s.Mvps >= 3)
            {
                yield return (80 + Math.Min(7, s.Mvps.Value), $"{Capital(Word(s.Mvps.Value))} fois MVP en {played}.");
            }

            if (c.EvolutionStage >= 2)
            {
                yield return (79, $"Deux évolutions, {s.Kills} kill{Plural(s.Kills)}.");
            }

            if (c.ObtainedHow == "starter" && s.Games >= 5)
            {
                yield return (74, $"Là depuis la première game, {played} plus tôt.");
            }

            if (s.Games >= 5 && s.Wins == 0)
            {
                yield return (72, $"{Capital(played)} sans une victoire, et jamais un pas en arrière.");
            }

            if (s.Games >= 8 && s.Wins * 10 >= s.Games * 7)
            {
                yield return (70, $"{s.Wins} victoires en {played}.");
            }

            if (c.Level >= 20)
            {
                yield return (68, $"Niveau {c.Level}, rien que ça.");
            }

            if (s.Kills >= 60)
            {
                yield return (60, $"{s.Kills} kills en {played}.");
            }

            if (c.ObtainedHow == "egg" && s.Games > 0)
            {
                yield return (45, $"Un œuf, {played}, une vie.");
            }

            if (c.EvolutionStage == 1)
            {
                yield return (40, $"Une évolution, {s.Kills} kill{Plural(s.Kills)}.");
            }
        }

        private static IEnumerable<(int Rarity, string Text)> Ends(PokelolRunState run, PokelolChampion c, PokelolGameRecord? last)
        {
            if (c.DeathCause is not ("hp" or "defeat"))
            {
                yield return (0, c.Idle > 0 ? $"{Capital(Games(c.Idle))} sans jouer, et la porte." : "Un matin, la place était vide.");
                yield break;
            }

            if (last is null || last.Uid != c.Uid)
            {
                yield return (0, "Une brûlure a fait le reste, sur le banc.");
                yield break;
            }

            var against = c.DeathAgainst?.Name;
            yield return (0, against is null ? $"La route s’arrête en game {last.No}." : $"{against} ferme le livre en game {last.No}.");
            if (last.Wounds?.Trial > 0 && last.Trial is { } trial)
            {
                yield return (90, trial.Monster switch { "gromp" => "Le Gromp gardait", "wolves" => "Les Loups gardaient", _ => "Les Krugs gardaient" } + " la route du Centre.");
            }

            if (last.Win)
            {
                yield return (80, "La dernière game était pourtant gagnée.");
            }

            var killer = last.Enemies.MaxBy(e => e.KilledMe);
            if (last.Nemesis is { Struck: true } nemesis)
            {
                yield return (78, $"{nemesis.Name}, encore {nemesis.Name}.");
            }

            if (killer?.KilledMe >= 3)
            {
                yield return (74, $"Il aura fallu {(killer.KilledMe == 3 ? "trois fois" : $"{Word(killer.KilledMe)} fois")} {killer.Name} pour en venir à bout.");
            }

            if (ShortLived(c) && run.ValidGames - run.LastPcAccess >= last.No - c.ObtainedGame)
            {
                yield return (72, "Même le PC n’a pas eu le temps de s’ouvrir.");
            }

            if (last.Wounds?.Ailment > 0)
            {
                yield return (66, "Une brûlure a fait le reste.");
            }

            if (last.Surrender)
            {
                yield return (64, against is null ? "Un abandon de trop." : $"Un abandon de trop face à {against}.");
            }

            if (last.Wounds?.Blizzard > 0)
            {
                yield return (62, "Le blizzard a pris ce qui restait.");
            }

            if (last.Wounds?.Criticals >= 2)
            {
                yield return (58, $"{Capital(Word(last.Wounds.Criticals))} coups critiques, et le silence.");
            }

            if (last.Deaths >= 10)
            {
                yield return (50, $"{last.Deaths} morts dans la dernière, c’était trop.");
            }
        }

        // Captured, then lost within two games.
        private static bool ShortLived(PokelolChampion c)
            => c.ObtainedHow is "wheel" or "kill" && c.Stats.Games <= 1 && c.DeathGame - c.ObtainedGame is >= 0 and <= 2;

        private static string Games(int n) => $"{Word(n)} game{Plural(n)}";

        private static string Word(int n) => n >= 0 && n < Numbers.Length ? Numbers[n] : n.ToString(System.Globalization.CultureInfo.InvariantCulture);

        private static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

        private static string Plural(int n) => n > 1 ? "s" : string.Empty;
    }
}
