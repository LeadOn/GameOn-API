// <copyright file="RiotUniverseService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotUniverse.Implementations
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.External.Common;
    using GameOn.External.RiotUniverse.Interfaces;
    using GameOn.External.RiotUniverse.Models;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// Reads the search index of Riot's Universe site, the one public source that files every champion
    /// under a region. A champion with no region there is filed as <c>unaffiliated</c>.
    /// </summary>
    public class RiotUniverseService : HttpServiceBase, IRiotUniverseService
    {
        private const string IndexUrl = "https://universe-meeps.leagueoflegends.com/v1/fr_fr/search/index.json";

        // The lore moves with new champions, a few times a year: one read a day is plenty.
        private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);
        private static RiotUniverseFactions? cached;
        private static DateTime cachedOn;

        private readonly HttpClient client;

        /// <summary>
        /// Initializes a new instance of the <see cref="RiotUniverseService"/> class.
        /// </summary>
        /// <param name="client">HTTP client.</param>
        public RiotUniverseService(HttpClient client)
        {
            this.client = client;
        }

        /// <inheritdoc />
        public async Task<RiotUniverseFactions?> GetFactions(CancellationToken cancellationToken)
        {
            var hit = cached;
            if (hit is not null && DateTime.UtcNow - cachedOn < CacheDuration)
            {
                return hit;
            }

            var request = new HttpRequestMessage(HttpMethod.Get, IndexUrl);
            request.Headers.Add("Accept", "application/json");
            var index = await RunRequest<JObject>(this.client, request, cancellationToken);
            if (index is null)
            {
                return hit;
            }

            var factions = new RiotUniverseFactions();
            foreach (var champion in (index["champions"] as JArray) ?? new JArray())
            {
                var slug = (string?)champion["slug"];
                var faction = (string?)champion["associated-faction-slug"];
                if (!string.IsNullOrEmpty(slug) && !string.IsNullOrEmpty(faction))
                {
                    factions.ChampionFactions[slug.ToLowerInvariant()] = faction;
                }
            }

            foreach (var faction in (index["factions"] as JArray) ?? new JArray())
            {
                var slug = (string?)faction["slug"];
                var name = (string?)faction["name"];
                if (!string.IsNullOrEmpty(slug) && !string.IsNullOrEmpty(name))
                {
                    factions.FactionNames[slug] = name;
                }
            }

            if (factions.ChampionFactions.Count == 0)
            {
                return hit;
            }

            cached = factions;
            cachedOn = DateTime.UtcNow;
            return factions;
        }
    }
}
