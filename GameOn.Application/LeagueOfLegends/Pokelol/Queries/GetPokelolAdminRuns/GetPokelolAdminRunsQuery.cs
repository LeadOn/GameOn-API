// <copyright file="GetPokelolAdminRunsQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolAdminRuns
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// Every run, any status, the latest changed first: the admin space's list.
    /// </summary>
    public class GetPokelolAdminRunsQuery : IRequest<List<PokelolAdminRunDto>>
    {
    }
}
