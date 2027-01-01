// <copyright file="PokelolEngine.Memorial.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <content>
    /// The graves, for every version of the rules: their epitaph is written when the champion falls (PokelolEpitaphs), and the
    /// other players may leave a flower on them. Neither changes anything in the run.
    /// </content>
    public static partial class PokelolEngine
    {
        /// <summary>
        /// Leaves a flower on a grave: one per player, never on one's own run.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="uid">UID of the fallen champion.</param>
        /// <param name="playerId">Who leaves it.</param>
        /// <param name="name">Their nickname.</param>
        /// <param name="now">Current time.</param>
        public static void LeaveFlower(PokelolRunState run, string uid, int playerId, string name, DateTime now)
        {
            if (run.PlayerId == playerId)
            {
                Fail("Les fleurs viennent des autres : pas sur les tombes de ta propre run.");
            }

            var c = GetChamp(run, uid);
            if (c is null || c.Status is not ("dead" or "gone"))
            {
                Fail("Il n’y a pas de tombe à fleurir ici.");
            }

            if (c!.Flowers.Any(f => f.PlayerId == playerId))
            {
                Fail($"Tu as déjà fleuri la tombe de {Short(c)}.");
            }

            c.Flowers.Add(new PokelolFlower { PlayerId = playerId, Name = name, On = now });
        }

        /// <summary>
        /// Keeps the flowers left since a run was saved, when that earlier run is brought back (undo): they are not the owner's.
        /// </summary>
        /// <param name="restored">The run brought back.</param>
        /// <param name="current">The run as it was until now.</param>
        public static void KeepFlowers(PokelolRunState restored, PokelolRunState current)
        {
            foreach (var c in restored.Champions.Where(c => c.Status is "dead" or "gone"))
            {
                c.Flowers = GetChamp(current, c.Uid)?.Flowers ?? c.Flowers;
            }
        }
    }
}
