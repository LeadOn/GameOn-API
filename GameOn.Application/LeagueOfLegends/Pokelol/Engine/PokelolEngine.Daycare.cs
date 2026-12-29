// <copyright file="PokelolEngine.Daycare.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <content>
    /// The daycare (rules version 6): on the way now and then, it keeps two champions of the team for a few games and gives
    /// them back with an egg of theirs.
    /// </content>
    public static partial class PokelolEngine
    {
        // For how many games that count it keeps them: drawn between the two, told when they are left.
        private const int DaycareStayMin = 3;
        private const int DaycareStayMax = 5;

        /// <summary>
        /// In how many games that count the team reaches the next daycare.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>1 when the next game leads to it; null before rules version 6.</returns>
        public static int? DaycareIn(PokelolRunState run)
            => run.Version < RulesV6 ? null : Math.Max(1, DaycareWait(run));

        /// <summary>
        /// Leaves two champions of the team at the daycare reached: they come back a few games later with an egg of theirs.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uids">Champion UIDs, two: the egg's parents.</param>
        /// <param name="ctx">Engine context, positions and regions set.</param>
        /// <returns>The outcome.</returns>
        public static PokelolOutcome LeaveAtDaycare(PokelolRunState run, IReadOnlyList<string> uids, PokelolContext ctx)
        {
            if (!IsLive(run) || run.Daycare is not { Uids.Count: 0 } daycare)
            {
                return Fail<PokelolOutcome>("La Pension n’est pas ouverte.");
            }

            var left = uids.Distinct().Select(uid => GetChamp(run, uid)).ToList();
            if (left.Count != 2)
            {
                Fail("Choisis deux champions : ce sont les parents de l’œuf.");
            }

            if (left.Any(c => c is null || c.Status != "alive" || !run.Team.Contains(c.Uid)))
            {
                Fail("La Pension ne garde que des champions en vie de ton équipe.");
            }

            if (left.FirstOrDefault(c => c!.Ailment is not null) is { } sick)
            {
                Fail($"{Short(sick)} est malade : soigne-le avant de le laisser à la Pension.");
            }

            if (!TeamChamps(run).Any(c => !left.Contains(c) && PokelolRuleBook.IsPlayable(c, ctx.OwnedChampions)))
            {
                Fail("Garde au moins un champion jouable dans l’équipe.");
            }

            daycare.Egg = LayEgg(run, "daycare", "Œuf de la Pension", left.Select(c => (c!, "chosen")).ToList(), ctx);
            daycare.On = ctx.Now;
            daycare.Uids = left.Select(c => c!.Uid).ToList();
            daycare.Left = Between(DaycareStayMin, DaycareStayMax, $"daycare-stay:{run.Id}:{run.LastDaycare}");
            foreach (var c in left)
            {
                c!.Status = "daycare";
                c.RenameOpen = false;
            }

            var names = Names(left!);
            Log(run, "daycare", $"{names} à la Pension pour {daycare.Left} games", ctx.Now, champ: daycare.Uids[0]);
            return new PokelolOutcome { Toasts = { Toast("info", "À la Pension", $"{names} : de retour dans {daycare.Left} games, avec un œuf.", left[0]!.ChampionId) } };
        }

        private static int DaycareWait(PokelolRunState run)
            => GamesLeft(run, "daycare", run.Rules.DaycareMin, run.Rules.DaycareMax, run.LastDaycare);

        // Left open, it closes with the first game launched since: like a team change, it is not kept.
        private static void CloseDaycare(PokelolRunState run, PokelolNormalizedGame g, int gameNo, DateTime now)
        {
            if (run.Daycare is { Uids.Count: 0 } daycare && Follows(g, daycare.On))
            {
                run.Daycare = null;
                Log(run, "daycare", "La Pension ferme : aucun champion n’y a été laissé", now, gameNo);
            }
        }

        // After a game that counts: the champions it keeps come back once their time is up, and the next one is reached.
        private static void DaycarePasses(PokelolRunState run, PokelolGameRecord rec, DateTime launchedOn, DateTime endedOn, DateTime now, List<PokelolToast> toasts)
        {
            if (run.Daycare is { Uids.Count: > 0 } stay && launchedOn >= stay.On && --stay.Left <= 0)
            {
                ReturnFromDaycare(run, rec, endedOn, now, toasts);
            }

            if (run.Version >= RulesV6 && run.Daycare is null && DaycareWait(run) <= 0)
            {
                run.LastDaycare = run.ValidGames;
                run.Daycare = new PokelolDaycare { On = now };
                rec.Daycare = "open";
                Log(run, "daycare", "Une Pension est sur le chemin", now, rec.No);
                toasts.Add(Toast("capture", "Une Pension !", "Laisse-lui deux champions avant ta prochaine game : ils reviendront avec un œuf."));
            }
        }

        private static void ReturnFromDaycare(PokelolRunState run, PokelolGameRecord? rec, DateTime on, DateTime now, List<PokelolToast> toasts)
        {
            var back = run.Champions.Where(c => c.Status == "daycare").ToList();
            back.ForEach(c => c.Status = "alive");
            if (run.Daycare?.Egg is { } egg)
            {
                (egg.CreatedOn, egg.CreatedGame) = (on, rec?.No);
                run.Eggs.Add(egg);
                var who = back.Count > 0 ? $"{Names(back)} de retour de la Pension" : "La Pension a gardé un œuf";
                Log(run, "daycare", $"{who} : {egg.Name}, {string.Join(" · ", egg.Goals.Select(g => g.Label))}", now, rec?.No, back.FirstOrDefault()?.Uid);
                toasts.Add(Toast("capture", "La Pension te rend un œuf !", who, back.FirstOrDefault()?.ChampionId));
            }

            run.Daycare = null;
            if (rec is not null)
            {
                rec.Daycare = "back";
            }
        }
    }
}
