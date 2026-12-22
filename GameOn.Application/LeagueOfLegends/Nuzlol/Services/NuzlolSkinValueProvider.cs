// <copyright file="NuzlolSkinValueProvider.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Services
{
    using System.Text.Json;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.External.CommunityDragon.Interfaces;
    using GameOn.External.DataDragon.Models;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// What the skins are worth: <c>NuzlolSkinValues.json</c> (written by <c>scripts/generate_nuzlol_skin_values.cs</c>),
    /// then CommunityDragon's rarities for the skins it does not know.
    /// </summary>
    public class NuzlolSkinValueProvider : INuzlolSkinValueProvider
    {
        private static readonly TimeSpan RetryAfter = TimeSpan.FromHours(6);
        private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);
        private static readonly Lazy<Dictionary<int, int>> Shipped = new Lazy<Dictionary<int, int>>(ReadShipped);
        private static NuzlolSkinValues? cached;
        private static string? cachedVersion;
        private static DateTime retryOn = DateTime.MinValue;

        private readonly ICommunityDragonSkinService communityDragon;
        private readonly ILogger<NuzlolSkinValueProvider> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="NuzlolSkinValueProvider"/> class.
        /// </summary>
        /// <param name="communityDragon">CommunityDragon's skins.</param>
        /// <param name="logger">Logger.</param>
        public NuzlolSkinValueProvider(ICommunityDragonSkinService communityDragon, ILogger<NuzlolSkinValueProvider> logger)
        {
            this.communityDragon = communityDragon;
            this.logger = logger;
        }

        /// <inheritdoc />
        public async Task<NuzlolSkinValues> Get(DataDragonCatalog catalog, CancellationToken cancellationToken)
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

                var values = new NuzlolSkinValues { Values = new Dictionary<int, int>(Shipped.Value) };
                var missing = catalog.Champions
                    .SelectMany(c => c.RealSkins.Select(s => NuzlolSkinValues.IdOf(c.Key, s.Num)))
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
        private static NuzlolSkinValues? Fresh(DataDragonCatalog catalog)
            => cached is not null && cachedVersion == catalog.Version && DateTime.UtcNow < retryOn ? cached : null;

        private static Dictionary<int, int> ReadShipped()
        {
            using var stream = typeof(NuzlolSkinValueProvider).Assembly.GetManifestResourceStream("NuzlolSkinValues.json");
            return stream is null ? new Dictionary<int, int>() : JsonSerializer.Deserialize<Dictionary<int, int>>(stream) ?? new Dictionary<int, int>();
        }

        private async Task<bool> Complete(NuzlolSkinValues values, List<int> missing, CancellationToken cancellationToken)
        {
            try
            {
                using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                budget.CancelAfter(TimeSpan.FromSeconds(15));
                var rarities = await this.communityDragon.GetRarities(budget.Token);
                foreach (var id in missing.Where(rarities.ContainsKey))
                {
                    values.Values[id] = NuzlolSkinValues.OfRarity(rarities[id]);
                }

                return true;
            }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                this.logger.LogWarning(error, "NuzLoL: the rarity of {Count} new skins is unavailable, they count as plain ones.", missing.Count);
                return false;
            }
        }
    }
}
