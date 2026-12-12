// <copyright file="PokelolKit.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The build a champion has to play: finished items and keystone.
    /// </summary>
    public class PokelolKit
    {
        /// <summary>
        /// Gets or sets the finished items of the build (six at most).
        /// </summary>
        public List<int> Items { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the keystone rune imposed.
        /// </summary>
        public int? Keystone { get; set; }

        /// <summary>
        /// Gets or sets the two summoner spells imposed, in any order. Drawn with the build (or those of the player
        /// killed for a drop); empty only for a build without them (the archetype alone): the next game with the
        /// champion fixes them then.
        /// </summary>
        public List<int> Spells { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the full rune page the build came with, for display.
        /// </summary>
        public PokelolRunePage? Page { get; set; }

        /// <summary>
        /// Gets or sets where the build comes from: opgg, kill, game or first-game.
        /// </summary>
        public string From { get; set; } = "first-game";

        /// <summary>
        /// Gets or sets the role the build was read for (OP.GG).
        /// </summary>
        public string? Role { get; set; }

        /// <summary>
        /// Gets or sets the player the build was taken from (kill drop).
        /// </summary>
        public string? Victim { get; set; }

        /// <summary>
        /// Gets or sets the run game that recorded the build.
        /// </summary>
        public int? Game { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the build is fixed (otherwise the next game respecting the archetype fixes it).
        /// </summary>
        public bool Recorded { get; set; }
    }
}
