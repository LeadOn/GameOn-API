// <copyright file="GetNuzlolLiveStatusQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolLiveStatus
{
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// What a game in progress means for the signed-in player's run: whether it counts, whether it is a capture
    /// game, and the champions a kill already dropped. Computed with the same draw as the end-of-game engine.
    /// </summary>
    public class GetNuzlolLiveStatusQuery : IRequest<NuzlolLiveStatusDto>
    {
        /// <summary>
        /// Gets or sets the signed-in user.
        /// </summary>
        public ConnectedPlayerDto ConnectedPlayer { get; set; } = new ConnectedPlayerDto();

        /// <summary>
        /// Gets or sets the game in progress, as the local bridge reads it.
        /// </summary>
        public NuzlolLiveRequestDto Live { get; set; } = new NuzlolLiveRequestDto();
    }
}
