// <copyright file="GetNuzlolMetaQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolMeta
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.External.DataDragon.Interfaces;
    using MediatR;

    /// <summary>
    /// GetNuzlolMetaQueryHandler class.
    /// </summary>
    public class GetNuzlolMetaQueryHandler : IRequestHandler<GetNuzlolMetaQuery, NuzlolMetaDto>
    {
        private readonly IDataDragonService dataDragon;
        private readonly INuzlolTraitProvider traits;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetNuzlolMetaQueryHandler"/> class.
        /// </summary>
        /// <param name="dataDragon">Data Dragon client.</param>
        /// <param name="traits">Champion positions and regions, shown when choosing an egg's parents.</param>
        public GetNuzlolMetaQueryHandler(IDataDragonService dataDragon, INuzlolTraitProvider traits)
        {
            this.dataDragon = dataDragon;
            this.traits = traits;
        }

        /// <inheritdoc/>
        public async Task<NuzlolMetaDto> Handle(GetNuzlolMetaQuery request, CancellationToken cancellationToken)
        {
            var catalog = await this.dataDragon.GetCatalog(cancellationToken);

            // Best effort: without them the egg dialog only loses its preview, the API still decides.
            var traits = await this.traits.Get(cancellationToken);
            return new NuzlolMetaDto
            {
                Version = catalog.Version,
                Champions = catalog.Champions
                    .OrderBy(c => c.Name, StringComparer.Create(new System.Globalization.CultureInfo("fr-FR"), true))
                    .Select(c =>
                    {
                        var region = traits?.RegionOf(c.Key);
                        return new NuzlolMetaChampionDto
                        {
                            Id = c.Id,
                            Key = c.Key,
                            Name = c.Name,
                            Title = c.Title,
                            Role = traits?.RoleOf(c.Key),
                            Region = region,
                            RegionName = region is null || traits is null ? null : traits.RegionName(region),
                        };
                    })
                    .ToList(),
                Items = catalog.Items.Values
                    .Where(i => i.OnSummonersRift && i.Gold > 0)
                    .OrderBy(i => i.Name)
                    .Select(i => new NuzlolMetaItemDto { Id = i.Id, Name = i.Name, Gold = i.Gold, Finished = NuzlolArchetypes.IsFinishedItem(i.Id, catalog) })
                    .ToList(),
                Runes = catalog.Runes
                    .Select(t => new NuzlolMetaRuneTreeDto
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Icon = t.Icon,
                        Keystones = t.Keystones.Select(k => new NuzlolMetaRuneDto { Id = k.Id, Name = k.Name, Icon = k.Icon }).ToList(),
                        Runes = t.Minors.Select(k => new NuzlolMetaRuneDto { Id = k.Id, Name = k.Name, Icon = k.Icon }).ToList(),
                        Rows = t.Rows.Select(row => row.ToList()).ToList(),
                    })
                    .ToList(),
                DefaultRules = NuzlolRuleBook.DefaultRules(),
                ShopItems = NuzlolRuleBook.ShopItems.ToList(),
                LootItems = NuzlolRuleBook.Loot.Select(x => x.Item).ToList(),
                LevelPerks = NuzlolRuleBook.LevelPerksOf(NuzlolEngine.CurrentVersion),
                LevelSlots = NuzlolRuleBook.LevelSlots(),
                ShardRows = NuzlolRunePages.ShardRows.Select(row => row.ToList()).ToList(),
                Archetypes = NuzlolArchetypes.All.ToList(),
            };
        }
    }
}
