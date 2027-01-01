// <copyright file="PokelolEngine.Nemesis.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <content>
    /// The nemesis (rules version 6): the enemy champion who killed the player the most over the run. It strikes harder, and
    /// killing it in a game won is a revenge.
    /// </content>
    public static partial class PokelolEngine
    {
        /// <summary>
        /// The gold a revenge pays.
        /// </summary>
        public const int RevengeGold = 100;

        // How many times a champion must have killed the player to be a nemesis.
        private const int NemesisKills = 5;

        /// <summary>
        /// The run's nemesis: the champion with the most kills on the player since it was last avenged on, the latest met when
        /// two are even.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <returns>The nemesis; null while nobody killed the player enough, and before rules version 6.</returns>
        public static PokelolNemesis? Nemesis(PokelolRunState run)
        {
            if (run.Version < RulesV6)
            {
                return null;
            }

            return run.Games
                .Where(g => g.Valid)
                .SelectMany(g => g.Enemies.Where(e => e.KilledMe > 0 && g.No > run.Avenged.GetValueOrDefault(e.Key)).Select(e => (g.No, Enemy: e)))
                .GroupBy(x => x.Enemy.Key)
                .Select(x => (Kills: x.Sum(y => y.Enemy.KilledMe), Last: x.MaxBy(y => y.No)))
                .Where(x => x.Kills >= NemesisKills)
                .OrderByDescending(x => x.Kills)
                .ThenByDescending(x => x.Last.No)
                .Select(x => new PokelolNemesis { Key = x.Last.Enemy.Key, Id = x.Last.Enemy.Id, Name = x.Last.Enemy.Name, Kills = x.Kills })
                .FirstOrDefault();
        }

        // The nemesis met in this game. It is avenged on when the player kills it, or helps to as a support, and wins: it pays, and
        // its count starts again from zero.
        private static void FaceNemesis(PokelolRunState run, PokelolNemesis? nemesis, PokelolGameRecord rec, bool rewarded, DateTime now, List<PokelolToast> toasts)
        {
            if (nemesis is null || rec.Enemies.FirstOrDefault(e => e.Key == nemesis.Key) is not { } enemy)
            {
                return;
            }

            var met = new PokelolNemesisGame { Key = nemesis.Key, Id = nemesis.Id, Name = nemesis.Name, Struck = enemy.KilledMe > 0 };
            rec.Nemesis = met;
            if (!rec.Win || !rewarded || (enemy.KillsByMe == 0 && !(rec.Position == "UTILITY" && enemy.AssistsByMe > 0)))
            {
                return;
            }

            met.Avenged = true;
            run.Avenged[nemesis.Key] = rec.No;
            if (run.Rules.ShopEnabled)
            {
                met.Gold = RevengeGold;
                rec.Gold += RevengeGold;
                run.Gold += RevengeGold;
            }

            // A champion falls against its lane opponent, but it may be the nemesis that killed it.
            bool Fell(PokelolChampion c) => c.DeathAgainst?.Key == nemesis.Key || run.Games.Find(g => g.No == c.DeathGame)?.Killer?.Key == nemesis.Key;
            foreach (var fallen in run.Champions.Where(c => c.Status == "dead" && Fell(c)))
            {
                fallen.AvengedGame ??= rec.No;
            }

            Log(run, "revenge", $"Vengeance ! {nemesis.Name}, ta Némésis, est tombée : {nemesis.Kills} morts effacées (+{met.Gold} or)", now, rec.No, rec.Uid);
            toasts.Add(Toast("capture", "Vengeance !", $"{nemesis.Name} n’est plus ta Némésis · +{met.Gold} or", nemesis.Id));
        }
    }
}
