// <copyright file="OpggBuildService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Implementations
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.External.Common;
    using GameOn.External.OpGg.Interfaces;
    using GameOn.External.OpGg.Models;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// Reads OP.GG's public champion API. DPM.lol publishes the same statistics but has no API and refuses
    /// automated reads, which is why the base build comes from here.
    /// </summary>
    public class OpggBuildService : HttpServiceBase, IOpggBuildService
    {
        private const string Api = "https://lol-api-champion.op.gg/api";

        // Builds move with the patch, not by the hour: one read per URL every six hours is plenty, and the
        // champion list is shared by every lookup.
        private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(6);
        private static readonly ConcurrentDictionary<string, (DateTime On, JObject Data)> Cache = new ConcurrentDictionary<string, (DateTime On, JObject Data)>();

        private readonly HttpClient client;

        /// <summary>
        /// Initializes a new instance of the <see cref="OpggBuildService"/> class.
        /// </summary>
        /// <param name="client">HTTP client.</param>
        public OpggBuildService(HttpClient client)
        {
            this.client = client;
        }

        private static string Region => (Environment.GetEnvironmentVariable("OPGG_REGION") ?? "EUW").Trim().ToUpperInvariant();

        /// <inheritdoc />
        public async Task<IReadOnlyList<OpggChampionRole>> GetChampionRoles(string championKey, CancellationToken cancellationToken)
        {
            var list = await this.Get($"{Api}/{Region}/champions/ranked", cancellationToken);
            var champion = (list?["data"] as JArray)?.FirstOrDefault(x => (string?)x["id"] == championKey);

            return (champion?["positions"] as JArray ?? new JArray())
                .Select(p => new OpggChampionRole
                {
                    Name = (string?)p["name"] ?? string.Empty,
                    Play = (long?)p["stats"]?["play"] ?? 0,
                    RoleRate = (double?)p["stats"]?["role_rate"] ?? 0,
                })
                .Where(x => x.Name.Length > 0)
                .OrderByDescending(x => x.Play)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<OpggChampionBuild?> GetChampionBuild(string championKey, string position, CancellationToken cancellationToken)
        {
            var root = await this.Get($"{Api}/{Region}/champions/ranked/{Uri.EscapeDataString(championKey)}/{Uri.EscapeDataString(position)}", cancellationToken);
            var data = root?["data"];
            if (data is null)
            {
                return null;
            }

            static IEnumerable<int> Ids(JToken? token) => (token?["ids"] as JArray ?? new JArray()).Select(x => (int?)x ?? 0).Where(x => x > 0);

            var items = Ids(data["core_items"]?.FirstOrDefault())
                .Concat(Ids(data["boots"]?.FirstOrDefault()))
                .Concat((data["last_items"] as JArray ?? new JArray()).SelectMany(Ids))
                .Distinct()
                .ToList();

            var rune = data["runes"]?.FirstOrDefault();
            static List<int> IntList(JToken? token) => (token as JArray ?? new JArray()).Select(x => (int?)x ?? 0).Where(x => x > 0).ToList();

            return new OpggChampionBuild
            {
                Position = position,
                Items = items,
                PrimaryStyle = (int?)rune?["primary_page_id"],
                SubStyle = (int?)rune?["secondary_page_id"],
                Perks = IntList(rune?["primary_rune_ids"]).Concat(IntList(rune?["secondary_rune_ids"])).ToList(),
                Shards = IntList(rune?["stat_mod_ids"]),
            };
        }

        /// <inheritdoc />
        public async Task<IReadOnlyDictionary<string, string>> GetMainPositions(CancellationToken cancellationToken)
        {
            var list = await this.Get($"{Api}/{Region}/champions/ranked", cancellationToken);
            var result = new Dictionary<string, string>();
            foreach (var champion in (list?["data"] as JArray) ?? new JArray())
            {
                var key = (string?)champion["id"];
                var main = (champion["positions"] as JArray ?? new JArray())
                    .OrderByDescending(p => (long?)p["stats"]?["play"] ?? 0)
                    .Select(p => (string?)p["name"])
                    .FirstOrDefault(n => !string.IsNullOrEmpty(n));
                if (!string.IsNullOrEmpty(key) && main is not null)
                {
                    result[key] = main;
                }
            }

            return result;
        }

        private async Task<JObject?> Get(string url, CancellationToken cancellationToken)
        {
            if (Cache.TryGetValue(url, out var hit) && DateTime.UtcNow - hit.On < CacheDuration)
            {
                return hit.Data;
            }

            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("Accept", "application/json");
            var data = await RunRequest<JObject>(this.client, request, cancellationToken);

            if (data is not null)
            {
                if (Cache.Count > 400)
                {
                    Cache.Clear();
                }

                Cache[url] = (DateTime.UtcNow, data);
            }

            return data;
        }
    }
}
