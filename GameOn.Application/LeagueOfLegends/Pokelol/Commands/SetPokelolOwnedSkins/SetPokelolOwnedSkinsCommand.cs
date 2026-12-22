// <copyright file="SetPokelolOwnedSkinsCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.SetPokelolOwnedSkins
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// Stores the skins the signed-in player owns, as the local bridge read them from the League client, and
    /// draws the skins of the champions that were waiting for them. Answers null to a player without access to PokeLoL, or
    /// while it is closed: the skins are stored, no run is read nor moved.
    /// </summary>
    public class SetPokelolOwnedSkinsCommand : IRequest<PokelolMeDto?>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets a value indicating whether the user is an admin, for the default rules of the answer.
        /// </summary>
        public bool IsAdmin { get; set; }

        /// <summary>
        /// Gets or sets the skins.
        /// </summary>
        public PokelolOwnedSkinsRequest Request { get; set; } = new PokelolOwnedSkinsRequest();
    }
}
