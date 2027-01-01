// <copyright file="LoLMatchFetch.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Services
{
    using GameOn.External.RiotGames.Models.DTOs;

    /// <summary>
    /// A game as read from Riot: both halves of it, or the reason why there is nothing.
    /// </summary>
    /// <param name="Status"><see cref="LoLGameImportStatus.Done"/> when the game was read whole.</param>
    /// <param name="Match">The game, null on a failure.</param>
    /// <param name="Timeline">Its timeline, null on a failure.</param>
    public sealed record LoLMatchFetch(LoLGameImportStatus Status, MatchDto? Match = null, TimelineDto? Timeline = null);
}
