// <copyright file="GetPokelolLeaderboardQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolLeaderboard
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// The crew's survival leaderboard: each player's longest run, the longest first.
    /// </summary>
    public class GetPokelolLeaderboardQuery : IRequest<List<PokelolLeaderboardEntryDto>>
    {
    }
}
