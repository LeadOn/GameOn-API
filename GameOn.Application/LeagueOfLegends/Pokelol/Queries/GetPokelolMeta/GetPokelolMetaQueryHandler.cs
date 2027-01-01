// <copyright file="GetPokelolMetaQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolMeta
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Interfaces;
    using MediatR;

    /// <summary>
    /// GetPokelolMetaQueryHandler class.
    /// </summary>
    public class GetPokelolMetaQueryHandler : IRequestHandler<GetPokelolMetaQuery, PokelolMetaDto>
    {
        private readonly IDataDragonService dataDragon;
        private readonly IPokelolTraitProvider traits;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolMetaQueryHandler"/> class.
        /// </summary>
        /// <param name="dataDragon">Data Dragon client.</param>
        /// <param name="traits">Champion positions and regions, shown when choosing an egg's parents.</param>
        public GetPokelolMetaQueryHandler(IDataDragonService dataDragon, IPokelolTraitProvider traits)
        {
            this.dataDragon = dataDragon;
            this.traits = traits;
        }

        /// <inheritdoc/>
        public async Task<PokelolMetaDto> Handle(GetPokelolMetaQuery request, CancellationToken cancellationToken)
        {
            var catalog = await this.dataDragon.GetCatalog(cancellationToken);

            // Best effort: without them the egg dialog only loses its preview, the API still decides.
            var traits = await this.traits.Get(cancellationToken);
            return new PokelolMetaDto
            {
                Version = catalog.Version,
                Champions = catalog.Champions
                    .OrderBy(c => c.Name, StringComparer.Create(new System.Globalization.CultureInfo("fr-FR"), true))
                    .Select(c =>
                    {
                        var region = traits?.RegionOf(c.Key);
                        return new PokelolMetaChampionDto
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
                    .Select(i => new PokelolMetaItemDto { Id = i.Id, Name = i.Name, Gold = i.Gold, Finished = PokelolArchetypes.IsFinishedItem(i.Id, catalog) })
                    .ToList(),
                Runes = catalog.Runes
                    .Select(t => new PokelolMetaRuneTreeDto
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Icon = t.Icon,
                        Keystones = t.Keystones.Select(k => new PokelolMetaRuneDto { Id = k.Id, Name = k.Name, Icon = k.Icon }).ToList(),
                        Runes = t.Minors.Select(k => new PokelolMetaRuneDto { Id = k.Id, Name = k.Name, Icon = k.Icon }).ToList(),
                        Rows = t.Rows.Select(row => row.ToList()).ToList(),
                    })
                    .ToList(),
                DefaultRules = PokelolRuleBook.DefaultRules(),
                ShopItems = PokelolRuleBook.ShopItems.ToList(),
                LootItems = PokelolRuleBook.Loot.Select(x => x.Item).ToList(),
                HeldItems = PokelolEngine.HeldItems.ToList(),
                HeldGames = PokelolEngine.HeldGames,
                RevengeGold = PokelolEngine.RevengeGold,
                Paths = PokelolEngine.Paths.ToList(),
                RegionWeathers = PokelolEngine.RegionWeathers(),
                LevelPerks = PokelolRuleBook.LevelPerksOf(PokelolEngine.CurrentVersion),
                LevelSlots = PokelolRuleBook.LevelSlots(),
                ShardRows = PokelolRunePages.ShardRows.Select(row => row.ToList()).ToList(),
                Archetypes = PokelolArchetypes.All.ToList(),
            };
        }
    }
}
