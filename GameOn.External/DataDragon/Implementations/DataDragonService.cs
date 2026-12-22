// <copyright file="DataDragonService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.DataDragon.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.External.Common;
    using GameOn.External.DataDragon.Interfaces;
    using GameOn.External.DataDragon.Models;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// Reads Data Dragon in French and keeps the result for the whole process.
    /// </summary>
    public class DataDragonService : HttpServiceBase, IDataDragonService
    {
        private const string Cdn = "https://ddragon.leagueoflegends.com";
        private const string Language = "fr_FR";

        // Only the stats the archetype classifier reads.
        private static readonly string[] KeptStats =
        {
            "FlatMagicDamageMod", "FlatPhysicalDamageMod", "FlatCritChanceMod", "PercentAttackSpeedMod", "FlatHPPoolMod", "FlatArmorMod", "FlatSpellBlockMod",
        };

        // championFull weighs several megabytes and only moves on patch day: read twice a day at most.
        private static readonly SemaphoreSlim CacheLock = new SemaphoreSlim(1, 1);
        private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(12);

        private static DataDragonCatalog? cached;
        private static DateTime cachedOn = DateTime.MinValue;

        private readonly HttpClient client;

        /// <summary>
        /// Initializes a new instance of the <see cref="DataDragonService"/> class.
        /// </summary>
        /// <param name="client">HTTP client.</param>
        public DataDragonService(HttpClient client)
        {
            this.client = client;
        }

        /// <inheritdoc />
        public async Task<DataDragonCatalog> GetCatalog(CancellationToken cancellationToken)
        {
            if (cached is not null && DateTime.UtcNow - cachedOn < CacheDuration)
            {
                return cached;
            }

            await CacheLock.WaitAsync(cancellationToken);

            try
            {
                if (cached is not null && DateTime.UtcNow - cachedOn < CacheDuration)
                {
                    return cached;
                }

                var versions = await RunRequest<List<string>>(this.client, new HttpRequestMessage(HttpMethod.Get, $"{Cdn}/api/versions.json"), cancellationToken);
                var version = versions?.FirstOrDefault() ?? throw new InvalidOperationException("Data Dragon returned no version.");

                var champions = await RunRequest<JObject>(this.client, new HttpRequestMessage(HttpMethod.Get, $"{Cdn}/cdn/{version}/data/{Language}/championFull.json"), cancellationToken);
                var items = await RunRequest<JObject>(this.client, new HttpRequestMessage(HttpMethod.Get, $"{Cdn}/cdn/{version}/data/{Language}/item.json"), cancellationToken);
                var runes = await RunRequest<JArray>(this.client, new HttpRequestMessage(HttpMethod.Get, $"{Cdn}/cdn/{version}/data/{Language}/runesReforged.json"), cancellationToken);

                cached = new DataDragonCatalog
                {
                    Version = version,
                    Champions = ReadChampions(champions),
                    Items = ReadItems(items),
                    Runes = ReadRunes(runes),
                };
                cachedOn = DateTime.UtcNow;

                return cached;
            }
            finally
            {
                CacheLock.Release();
            }
        }

        private static List<DataDragonChampion> ReadChampions(JObject? root)
        {
            var data = root?["data"] as JObject;
            if (data is null)
            {
                return new List<DataDragonChampion>();
            }

            return data.Properties()
                .Select(x => x.Value)
                .Select(c => new DataDragonChampion
                {
                    Id = (string?)c["id"] ?? string.Empty,
                    Key = (string?)c["key"] ?? string.Empty,
                    Name = (string?)c["name"] ?? string.Empty,
                    Title = (string?)c["title"] ?? string.Empty,
                    Tags = c["tags"]?.Values<string>().OfType<string>().ToList() ?? new List<string>(),
                    Attack = (int?)c["info"]?["attack"] ?? 0,
                    Magic = (int?)c["info"]?["magic"] ?? 0,
                    Skins = (c["skins"] as JArray ?? new JArray())
                        .Select(s => new DataDragonSkin
                        {
                            Num = (int?)s["num"] ?? 0,
                            Name = (string?)s["name"] == "default" ? "Skin de base" : (string?)s["name"] ?? string.Empty,
                            Parent = (int?)s["parentSkin"],
                        })
                        .ToList(),
                })
                .Where(x => x.Key.Length > 0)
                .OrderBy(x => x.Name, StringComparer.Create(new System.Globalization.CultureInfo("fr-FR"), true))
                .ToList();
        }

        private static Dictionary<int, DataDragonItem> ReadItems(JObject? root)
        {
            var result = new Dictionary<int, DataDragonItem>();
            if (root?["data"] is not JObject data)
            {
                return result;
            }

            foreach (var property in data.Properties())
            {
                if (!int.TryParse(property.Name, out var id))
                {
                    continue;
                }

                var it = property.Value;
                var stats = new Dictionary<string, double>();
                foreach (var stat in KeptStats)
                {
                    var value = (double?)it["stats"]?[stat];
                    if (value is not null && value.Value != 0)
                    {
                        stats[stat] = value.Value;
                    }
                }

                // Data Dragon also lists other modes' copies of Rift items under six-digit ids (323190, a Locket of the
                // Iron Solari at 2600 gold besides the real 3190 at 2200; 66xxxx, another mode's own items), and they
                // still claim map 11: the Rift's shop only sells four-digit ids.
                var onRift = id < 10000 && ((bool?)it["maps"]?["11"] ?? true);
                result[id] = new DataDragonItem
                {
                    Id = id,
                    Name = PlainName((string?)it["name"]),
                    Gold = (int?)it["gold"]?["total"] ?? 0,
                    Tags = it["tags"]?.Values<string>().OfType<string>().ToList() ?? new List<string>(),
                    Stats = stats,
                    Into = (it["into"] as JArray)?.Count ?? 0,
                    From = (it["from"] as JArray)?.Select(x => int.TryParse((string?)x, out var f) ? f : 0).Where(f => f > 0).ToList() ?? new List<int>(),
                    Depth = (int?)it["depth"] ?? 1,
                    OnSummonersRift = onRift,
                    Purchasable = (bool?)it["gold"]?["purchasable"] ?? true,
                    Consumed = (bool?)it["consumed"] ?? false,
                };
            }

            return result;
        }

        // A few item names carry Riot's client markup (Gangplank's upgrades:
        // "<rarityLegendary>Feu à volonté</rarityLegendary><br><subtitleLeft>…"): the name is what comes
        // before the line break, without its tags.
        private static string PlainName(string? name)
        {
            if (string.IsNullOrEmpty(name) || !name.Contains('<', StringComparison.Ordinal))
            {
                return name ?? string.Empty;
            }

            var head = Regex.Split(name, @"<br\s*/?>", RegexOptions.IgnoreCase)[0];
            return Regex.Replace(head, "<[^>]*>", string.Empty).Trim();
        }

        private static List<DataDragonRuneTree> ReadRunes(JArray? root)
        {
            static List<DataDragonRune> Read(JToken? slot) => (slot?["runes"] as JArray ?? new JArray())
                .Select(r => new DataDragonRune
                {
                    Id = (int?)r["id"] ?? 0,
                    Name = (string?)r["name"] ?? string.Empty,
                    Icon = (string?)r["icon"] ?? string.Empty,
                })
                .ToList();

            return (root ?? new JArray())
                .Select(t => new DataDragonRuneTree
                {
                    Id = (int?)t["id"] ?? 0,
                    Name = (string?)t["name"] ?? string.Empty,
                    Icon = (string?)t["icon"] ?? string.Empty,
                    Keystones = Read(t["slots"]?.FirstOrDefault()),
                    Minors = (t["slots"] as JArray ?? new JArray()).Skip(1).SelectMany(Read).ToList(),
                    Rows = (t["slots"] as JArray ?? new JArray()).Skip(1).Select(slot => Read(slot).Select(r => r.Id).ToList()).ToList(),
                })
                .ToList();
        }
    }
}
