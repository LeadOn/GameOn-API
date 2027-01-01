// <copyright file="PokelolChampionStatusDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What the rules say about a champion right now.
    /// </summary>
    public class PokelolChampionStatusDto
    {
        /// <summary>
        /// Gets or sets a value indicating whether the champion is capricious: its next game is played with the build it insists on (<see cref="PokelolChampion.Whim"/>).
        /// </summary>
        public bool Resting { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the champion rests or is frozen but plays normally all the same: nobody else of the
        /// team can be played (resting or frozen too, or not owned in League). Its rest only runs down on games played without it.
        /// </summary>
        public bool RestWaived { get; set; }

        /// <summary>
        /// Gets or sets the risks of leaving, and what to do.
        /// </summary>
        public List<PokelolLeaveRisk> Risks { get; set; } = new List<PokelolLeaveRisk>();

        /// <summary>
        /// Gets or sets how many extra item slots the champion's level opens (one per level from 2, nine at most). A shiny
        /// fills none: it plays what it wants.
        /// </summary>
        public int ExtraItemSlots { get; set; }

        /// <summary>
        /// Gets or sets the valid games the champion still waits before it may parent another egg; 0 when it may.
        /// </summary>
        public int EggWait { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the champion may parent an egg right now.
        /// </summary>
        public bool EggParent { get; set; }

        /// <summary>
        /// Gets or sets the evolution its level allows and it has not had yet (from rules version 5), null without one.
        /// </summary>
        public PokelolEvolutionOfferDto? Evolution { get; set; }

        /// <summary>
        /// Gets or sets the skins its owner may dress it in whenever they like: a shiny's, every one of its champion (from rules version 6);
        /// null for any other.
        /// </summary>
        public List<PokelolSkinDto>? Skins { get; set; }

        /// <summary>
        /// Gets or sets what the weather over the next game does to it because of its region, null for nothing.
        /// </summary>
        public PokelolRegionEffect? Region { get; set; }
    }
}
