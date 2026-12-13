// <copyright file="GetSummonerCollectionQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Queries.GetSummonerCollection
{
    using System.Globalization;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetSummonerCollectionQueryHandler class.
    /// </summary>
    public class GetSummonerCollectionQueryHandler : IRequestHandler<GetSummonerCollectionQuery, LoLCollectionDto?>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetSummonerCollectionQueryHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public GetSummonerCollectionQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc />
        public async Task<LoLCollectionDto?> Handle(GetSummonerCollectionQuery request, CancellationToken cancellationToken)
        {
            var profile = await this.context.PokelolProfiles
                .AsNoTracking()
                .Where(x => x.PlayerId == request.PlayerId)
                .Select(x => new { x.OwnedSkins, x.OwnedChampions, x.OwnedSkinsUpdatedOn })
                .FirstOrDefaultAsync(cancellationToken);

            // Never read by the desktop app: no content.
            if (profile?.OwnedSkins is null)
            {
                return null;
            }

            // Both lists are written by PokeLoL's skins route, keys checked there.
            var skins = PokelolJson.ReadOrDefault<Dictionary<string, List<int>>>(profile.OwnedSkins) ?? new Dictionary<string, List<int>>();
            var champions = PokelolJson.ReadOrDefault<List<string>>(profile.OwnedChampions);

            var bySkin = skins
                .Select(x => (Ok: int.TryParse(x.Key, NumberStyles.None, CultureInfo.InvariantCulture, out var id), Id: id, Numbers: x.Value ?? new List<int>()))
                .Where(x => x.Ok && x.Id > 0 && x.Numbers.Count > 0)
                .OrderBy(x => x.Id)
                .Select(x => new LoLCollectionChampionDto
                {
                    ChampionId = x.Id,
                    SkinIds = x.Numbers.Where(n => n > 0).Distinct().OrderBy(n => n).Select(n => (x.Id * 1000) + n).ToList(),
                })
                .ToList();

            return new LoLCollectionDto
            {
                ReadOn = profile.OwnedSkinsUpdatedOn,
                OwnedChampionIds = champions?
                    .Select(x => int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : 0)
                    .Where(x => x > 0)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList(),
                SkinCount = bySkin.Sum(x => x.SkinIds.Count),
                Skins = bySkin,
            };
        }
    }
}
