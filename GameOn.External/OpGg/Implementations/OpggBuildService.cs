// <copyright file="OpggBuildService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Implementations
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.External.Common;
    using GameOn.External.Common.Exceptions;
    using GameOn.External.OpGg.Interfaces;
    using GameOn.External.OpGg.Models;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// Reads OP.GG's public champion API. DPM.lol publishes the same statistics but has no API and refuses
    /// automated reads, which is why the base builds come from here.
    /// </summary>
    public class OpggBuildService : HttpServiceBase, IOpggBuildService
    {
        private const string Api = "https://lol-api-champion.op.gg/api";

        // How much of each position is kept: generous on purpose, the caller applies its own thresholds. Enough to
        // fill six finished items from any core path once components are dropped.
        private const int MaxCores = 8;
        private const int MaxBoots = 3;
        private const int MaxLastItems = 15;
        private const int MaxRunePages = 5;

        // Builds move with the patch, not by the hour: one read per URL every six hours is plenty, and the
        // champion list is shared by every lookup.
        private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(6);
        private static readonly ConcurrentDictionary<string, (DateTime On, JObject Data)> Cache = new ConcurrentDictionary<string, (DateTime On, JObject Data)>();

        // OP.GG's main list only shows a champion's main positions; every position has a build page, so all five are
        // read and the games played there tell whether the position counts.
        private static readonly string[] Positions = { "TOP", "JUNGLE", "MID", "ADC", "SUPPORT" };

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
        public async Task<IReadOnlyList<OpggPositionBuilds>> GetChampionBuilds(string championKey, CancellationToken cancellationToken)
        {
            var reads = Positions.Select(p => this.GetPositionBuilds(championKey, p, cancellationToken)).ToList();
            var builds = await Task.WhenAll(reads);

            return builds
                .Where(b => b is not null && b.Games > 0)
                .Select(b => b!)
                .OrderByDescending(b => b.Games)
                .ThenBy(b => b.Position, StringComparer.Ordinal)
                .ToList();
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

        private static List<int> IntList(JToken? token) => (token as JArray ?? new JArray()).Select(x => (int?)x ?? 0).Where(x => x > 0).ToList();

        private static List<OpggItemPick> Picks(JToken? token, int max)
            => (token as JArray ?? new JArray())
                .Select(x => new OpggItemPick { Ids = IntList(x["ids"]), PickRate = (double?)x["pick_rate"] ?? 0 })
                .Where(x => x.Ids.Count > 0)
                .Take(max)
                .ToList();

        // The games played at a position: OP.GG gives every list as play counts with the share of the position they
        // stand for, so any entry tells the total. The summoner spells are always there, every game has two.
        private static long GamesOf(JToken data)
        {
            foreach (var list in new[] { "summoner_spells", "starter_items", "rune_pages" })
            {
                var first = (data[list] as JArray)?.FirstOrDefault();
                var play = (double?)first?["play"] ?? 0;
                var rate = (double?)first?["pick_rate"] ?? 0;
                if (play > 0 && rate > 0)
                {
                    return (long)Math.Round(play / rate);
                }
            }

            return 0;
        }

        private async Task<OpggPositionBuilds?> GetPositionBuilds(string championKey, string position, CancellationToken cancellationToken)
        {
            JObject? root;
            try
            {
                root = await this.Get($"{Api}/{Region}/champions/ranked/{Uri.EscapeDataString(championKey)}/{Uri.EscapeDataString(position)}", cancellationToken);
            }
            catch (ExternalApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                // A position nobody plays the champion at.
                return null;
            }

            var data = root?["data"];
            if (data is null || data.Type != JTokenType.Object)
            {
                return null;
            }

            // One page per keystone family: the family's most played full page, at the family's pick rate.
            var pages = new List<OpggRunePage>();
            foreach (var family in (data["rune_pages"] as JArray) ?? new JArray())
            {
                var rune = (family["builds"] as JArray)?.FirstOrDefault() ?? family;
                var perks = IntList(rune["primary_rune_ids"]).Concat(IntList(rune["secondary_rune_ids"])).ToList();
                if (perks.Count == 0)
                {
                    continue;
                }

                pages.Add(new OpggRunePage
                {
                    Keystone = perks[0],
                    PrimaryStyle = (int?)rune["primary_page_id"],
                    SubStyle = (int?)rune["secondary_page_id"],
                    Perks = perks,
                    Shards = IntList(rune["stat_mod_ids"]),
                    PickRate = (double?)family["pick_rate"] ?? 0,
                });
            }

            return new OpggPositionBuilds
            {
                Position = position,
                Games = GamesOf(data),
                Cores = Picks(data["core_items"], MaxCores),
                Boots = Picks(data["boots"], MaxBoots),
                LastItems = Picks(data["last_items"], MaxLastItems),
                RunePages = pages.Take(MaxRunePages).ToList(),
                Spells = Picks(data["summoner_spells"], 3).Where(x => x.Ids.Count == 2).ToList(),
            };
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
                // Five build pages per champion are read now: room for a few dozen champions between two patches.
                if (Cache.Count > 1000)
                {
                    Cache.Clear();
                }

                Cache[url] = (DateTime.UtcNow, data);
            }

            return data;
        }
    }
}
