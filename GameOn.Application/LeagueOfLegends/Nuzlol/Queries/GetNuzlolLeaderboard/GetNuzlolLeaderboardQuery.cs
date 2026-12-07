// <copyright file="GetNuzlolLeaderboardQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolLeaderboard
{
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// The crew's survival leaderboard: each player's longest run, the longest first.
    /// </summary>
    public class GetNuzlolLeaderboardQuery : IRequest<List<NuzlolLeaderboardEntryDto>>
    {
    }
}
