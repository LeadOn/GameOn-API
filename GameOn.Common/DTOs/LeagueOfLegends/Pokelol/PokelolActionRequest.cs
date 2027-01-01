// <copyright file="PokelolActionRequest.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.DTOs.LeagueOfLegends.Pokelol
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The parameters of an action on a run. Each action reads the ones it needs.
    /// </summary>
    public class PokelolActionRequest
    {
        /// <summary>
        /// Gets or sets the champion acted on (UID).
        /// </summary>
        public string? Uid { get; set; }

        /// <summary>
        /// Gets or sets the capture wheel acted on.
        /// </summary>
        public string? WheelId { get; set; }

        /// <summary>
        /// Gets or sets the starter picked.
        /// </summary>
        public int? Index { get; set; }

        /// <summary>
        /// Gets or sets the nickname to give.
        /// </summary>
        public string? Nickname { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the wheel spin is a reroll.
        /// </summary>
        public bool Reroll { get; set; }

        /// <summary>
        /// Gets or sets where a champion moves: team or pc; or the build put in order: kit, kit2 or extra.
        /// </summary>
        public string? To { get; set; }

        /// <summary>
        /// Gets or sets the extra item slot.
        /// </summary>
        public int? Slot { get; set; }

        /// <summary>
        /// Gets or sets the item.
        /// </summary>
        public int? ItemId { get; set; }

        /// <summary>
        /// Gets or sets the keystone rune.
        /// </summary>
        public int? Keystone { get; set; }

        /// <summary>
        /// Gets or sets the rune page, from rules version 2: the new page of `keystone` and the second page of
        /// `extra-keystone`, always whole, never the keystone alone.
        /// </summary>
        public PokelolRunePage? Page { get; set; }

        /// <summary>
        /// Gets or sets the build perk: build or second.
        /// </summary>
        public string? Perk { get; set; }

        /// <summary>
        /// Gets or sets the team champion leaving (team edit).
        /// </summary>
        public string? Out { get; set; }

        /// <summary>
        /// Gets or sets the PC champion joining (team edit).
        /// </summary>
        public string? In { get; set; }

        /// <summary>
        /// Gets or sets the shop item.
        /// </summary>
        public string? Item { get; set; }

        /// <summary>
        /// Gets or sets the champion a shop item is used on.
        /// </summary>
        public string? Target { get; set; }

        /// <summary>
        /// Gets or sets the new rules.
        /// </summary>
        public PokelolRules? Rules { get; set; }

        /// <summary>
        /// Gets or sets the parents chosen for an egg, by champion UID (one for a rare egg, two for a legendary one or the daycare).
        /// </summary>
        public List<string>? Parents { get; set; }

        /// <summary>
        /// Gets or sets a skin number (evolve).
        /// </summary>
        public int? Skin { get; set; }

        /// <summary>
        /// Gets or sets the champions' UIDs in their new order (order, with <see cref="To"/> team or pc).
        /// </summary>
        public List<string>? Order { get; set; }

        /// <summary>
        /// Gets or sets the items of a build in their new order (order-items, with <see cref="Uid"/> and <see cref="To"/>).
        /// </summary>
        public List<int>? Items { get; set; }

        /// <summary>
        /// Gets or sets the chest to open.
        /// </summary>
        public string? LootId { get; set; }

        /// <summary>
        /// Gets or sets the path chosen at a crossroads, null to stay on the road.
        /// </summary>
        public string? Path { get; set; }
    }
}
