// <copyright file="GetNuzlolMetaQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolMeta
{
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// The patch data and rules the NuzLoL pages render: champions, items, keystones, shop, level perks.
    /// </summary>
    public class GetNuzlolMetaQuery : IRequest<NuzlolMetaDto>
    {
    }
}
