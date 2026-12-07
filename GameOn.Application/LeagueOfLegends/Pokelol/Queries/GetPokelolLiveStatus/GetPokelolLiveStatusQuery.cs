// <copyright file="GetPokelolLiveStatusQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolLiveStatus
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// What a game in progress means for the signed-in player's run: whether it counts, whether it is a capture
    /// game, and the champions a kill already dropped. Computed with the same draw as the end-of-game engine.
    /// </summary>
    public class GetPokelolLiveStatusQuery : IRequest<PokelolLiveStatusDto>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets the game in progress, as the local bridge reads it.
        /// </summary>
        public PokelolLiveRequestDto Live { get; set; } = new PokelolLiveRequestDto();
    }
}
