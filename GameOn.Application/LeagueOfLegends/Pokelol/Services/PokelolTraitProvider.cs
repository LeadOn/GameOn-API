// <copyright file="PokelolTraitProvider.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.External.DataDragon.Interfaces;
    using GameOn.External.OpGg.Interfaces;
    using GameOn.External.RiotUniverse.Interfaces;
    using Microsoft.Extensions.Logging;

    /// <inheritdoc />
    public class PokelolTraitProvider : IPokelolTraitProvider
    {
        // Positions move with the meta and regions with new champions: six hours is plenty for both.
        private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(6);
        private static readonly TimeSpan FailureBackoff = TimeSpan.FromMinutes(5);
        private static PokelolTraits? cached;
        private static DateTime cachedOn = DateTime.MinValue;
        private static DateTime failedUntil = DateTime.MinValue;

        private readonly IDataDragonService dataDragon;
        private readonly IOpggBuildService opgg;
        private readonly IRiotUniverseService universe;
        private readonly ILogger<PokelolTraitProvider> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="PokelolTraitProvider"/> class.
        /// </summary>
        /// <param name="dataDragon">Data Dragon service.</param>
        /// <param name="opgg">OP.GG service.</param>
        /// <param name="universe">Riot Universe service.</param>
        /// <param name="logger">Logger.</param>
        public PokelolTraitProvider(IDataDragonService dataDragon, IOpggBuildService opgg, IRiotUniverseService universe, ILogger<PokelolTraitProvider> logger)
        {
            this.dataDragon = dataDragon;
            this.opgg = opgg;
            this.universe = universe;
            this.logger = logger;
        }

        /// <inheritdoc />
        public async Task<PokelolTraits?> Get(CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            if (cached is not null && now - cachedOn < CacheDuration)
            {
                return cached;
            }

            if (now < failedUntil)
            {
                return cached;
            }

            try
            {
                using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                budget.CancelAfter(TimeSpan.FromSeconds(15));

                var catalog = await this.dataDragon.GetCatalog(budget.Token);
                var positions = await this.opgg.GetMainPositions(budget.Token);
                var factions = await this.universe.GetFactions(budget.Token);

                var traits = new PokelolTraits();
                foreach (var champion in catalog.Champions)
                {
                    if (positions.TryGetValue(champion.Key, out var role))
                    {
                        traits.Roles[champion.Key] = role;
                    }

                    // Universe slugs are the Data Dragon IDs in lower case (monkeyking, nunu, renataglasc).
                    if (factions is not null
                        && factions.ChampionFactions.TryGetValue(champion.Id.ToLowerInvariant(), out var region)
                        && region != "unaffiliated")
                    {
                        traits.Regions[champion.Key] = region;
                    }
                }

                if (factions is not null)
                {
                    foreach (var (slug, name) in factions.FactionNames)
                    {
                        traits.RegionNames[slug] = name;
                    }
                }

                if (traits.Roles.Count == 0 && traits.Regions.Count == 0)
                {
                    failedUntil = now + FailureBackoff;
                    return cached;
                }

                // Half an answer (one source down) is kept, but only until the next retry window.
                var complete = traits.Roles.Count > 0 && traits.Regions.Count > 0;
                cached = traits;
                cachedOn = complete ? now : now - CacheDuration + FailureBackoff;
                return traits;
            }
            catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                this.logger.LogWarning(error, "PokeLoL: champion positions and regions unavailable");
                failedUntil = now + FailureBackoff;
                return cached;
            }
        }
    }
}
