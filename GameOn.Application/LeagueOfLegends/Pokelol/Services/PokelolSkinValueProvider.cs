// <copyright file="PokelolSkinValueProvider.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using System.Text.Json;
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.External.CommunityDragon.Interfaces;
    using GameOn.External.DataDragon.Models;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// What the skins are worth: <c>PokelolSkinValues.json</c> (written by <c>scripts/generate_pokelol_skin_values.cs</c>),
    /// then CommunityDragon's rarities for the skins it does not know.
    /// </summary>
    public class PokelolSkinValueProvider : IPokelolSkinValueProvider
    {
        private static readonly TimeSpan RetryAfter = TimeSpan.FromHours(6);
        private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);
        private static readonly Lazy<Dictionary<int, int>> Shipped = new Lazy<Dictionary<int, int>>(ReadShipped);
        private static PokelolSkinValues? cached;
        private static string? cachedVersion;
        private static DateTime retryOn = DateTime.MinValue;

        private readonly ICommunityDragonSkinService communityDragon;
        private readonly ILogger<PokelolSkinValueProvider> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="PokelolSkinValueProvider"/> class.
        /// </summary>
        /// <param name="communityDragon">CommunityDragon's skins.</param>
        /// <param name="logger">Logger.</param>
        public PokelolSkinValueProvider(ICommunityDragonSkinService communityDragon, ILogger<PokelolSkinValueProvider> logger)
        {
            this.communityDragon = communityDragon;
            this.logger = logger;
        }

        /// <inheritdoc />
        public async Task<PokelolSkinValues> Get(DataDragonCatalog catalog, CancellationToken cancellationToken)
        {
            if (Fresh(catalog) is { } known)
            {
                return known;
            }

            await Gate.WaitAsync(cancellationToken);
            try
            {
                if (Fresh(catalog) is { } meanwhile)
                {
                    return meanwhile;
                }

                var values = new PokelolSkinValues { Values = new Dictionary<int, int>(Shipped.Value) };
                var missing = catalog.Champions
                    .SelectMany(c => c.RealSkins.Select(s => PokelolSkinValues.IdOf(c.Key, s.Num)))
                    .Where(id => !values.Values.ContainsKey(id))
                    .ToList();
                var complete = true;
                if (missing.Count > 0)
                {
                    complete = await this.Complete(values, missing, cancellationToken);
                }

                cached = values;
                cachedVersion = catalog.Version;
                retryOn = complete ? DateTime.MaxValue : DateTime.UtcNow + RetryAfter;
                return values;
            }
            finally
            {
                Gate.Release();
            }
        }

        // The values move with the patch only, or once an answer CommunityDragon missed is asked again.
        private static PokelolSkinValues? Fresh(DataDragonCatalog catalog)
            => cached is not null && cachedVersion == catalog.Version && DateTime.UtcNow < retryOn ? cached : null;

        private static Dictionary<int, int> ReadShipped()
        {
            using var stream = typeof(PokelolSkinValueProvider).Assembly.GetManifestResourceStream("PokelolSkinValues.json");
            return stream is null ? new Dictionary<int, int>() : JsonSerializer.Deserialize<Dictionary<int, int>>(stream) ?? new Dictionary<int, int>();
        }

        private async Task<bool> Complete(PokelolSkinValues values, List<int> missing, CancellationToken cancellationToken)
        {
            try
            {
                using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                budget.CancelAfter(TimeSpan.FromSeconds(15));
                var rarities = await this.communityDragon.GetRarities(budget.Token);
                foreach (var id in missing.Where(rarities.ContainsKey))
                {
                    values.Values[id] = PokelolSkinValues.OfRarity(rarities[id]);
                }

                return true;
            }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                this.logger.LogWarning(error, "PokeLoL: the rarity of {Count} new skins is unavailable, they count as plain ones.", missing.Count);
                return false;
            }
        }
    }
}
