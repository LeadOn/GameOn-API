// <copyright file="SetPokelolAccessCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Players.Commands.SetPokelolAccess
{
    using GameOn.Domain;
    using MediatR;

    /// <summary>
    /// SetPokelolAccessCommand class. Gives a player access to PokeLoL or takes it back, touching nothing else.
    /// </summary>
    public class SetPokelolAccessCommand : IRequest<Player?>
    {
        /// <summary>
        /// Gets or sets the ID of the player.
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the player may use PokeLoL.
        /// </summary>
        public bool Allowed { get; set; }
    }
}
