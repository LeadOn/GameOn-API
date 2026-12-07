// <copyright file="GetPokelolMetaQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolMeta
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using MediatR;

    /// <summary>
    /// The patch data and rules the PokeLoL pages render: champions, items, keystones, shop, level perks.
    /// </summary>
    public class GetPokelolMetaQuery : IRequest<PokelolMetaDto>
    {
    }
}
