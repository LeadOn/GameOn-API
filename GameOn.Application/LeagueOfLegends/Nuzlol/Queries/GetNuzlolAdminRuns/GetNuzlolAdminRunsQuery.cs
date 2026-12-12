// <copyright file="GetNuzlolAdminRunsQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolAdminRuns
{
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// Every run, any status, the latest changed first: the admin space's list.
    /// </summary>
    public class GetNuzlolAdminRunsQuery : IRequest<List<NuzlolAdminRunDto>>
    {
    }
}
