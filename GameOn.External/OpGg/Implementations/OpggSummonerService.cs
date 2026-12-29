// <copyright file="OpggSummonerService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.OpGg.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.External.Common;
    using GameOn.External.OpGg.Interfaces;
    using GameOn.External.OpGg.Models;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// Reads a League of Legends summoner's historical season ranks, peaks and most played champions through
    /// OP.GG's official MCP endpoint (<c>https://mcp-api.op.gg/mcp</c>).
    /// </summary>
    public class OpggSummonerService : HttpServiceBase, IOpggSummonerService
    {
        private const string Endpoint = "https://mcp-api.op.gg/mcp";

        private static readonly string[] ProfileFields =
        {
            "data.summoner.previous_seasons[].season_id",
            "data.summoner.previous_seasons[].tier_info.{division,lp,tier}",
            "data.summoner.previous_season_tiers[].season_id",
            "data.summoner.previous_season_tiers[].rank_entries[].game_type",
            "data.summoner.previous_season_tiers[].rank_entries[].rank_info.{created_at,division,elo,lose,lp,tier,win}",
            "data.summoner.previous_season_tiers[].rank_entries[].high_rank_info.{created_at,division,elo,lose,lp,tier,win}",
            "data.summoner.current_season_high_tiers.season_id",
            "data.summoner.current_season_high_tiers.rank_entries[].game_type",
            "data.summoner.current_season_high_tiers.rank_entries[].high_rank_info.{created_at,division,elo,lose,lp,tier,win}",
            "data.summoner.league_stats[].{game_type,win,lose}",
            "data.summoner.most_champions.{game_type,lose,play,season_id,win,year}",
            "data.summoner.most_champions.champion_stats[].{champion_name,id,play,win,lose}",
            "data.summoner.ladder_rank.{rank,total}",
        };

        private readonly HttpClient client;

        /// <summary>
        /// Initializes a new instance of the <see cref="OpggSummonerService"/> class.
        /// </summary>
        /// <param name="client">HTTP client.</param>
        public OpggSummonerService(HttpClient client)
        {
            this.client = client;
        }

        private static string Region => (Environment.GetEnvironmentVariable("OPGG_REGION") ?? "EUW").Trim().ToUpperInvariant();

        /// <summary>
        /// Converts a parsed OP.GG MCP payload into an <see cref="OpggSummonerProfile"/>.
        /// </summary>
        /// <param name="root">Token parsed by <see cref="OpggMcpNotationParser"/>.</param>
        /// <returns>The profile, or null when no summoner object is present.</returns>
        public static OpggSummonerProfile? FromPayload(JToken? root)
        {
            var summoner = root?["data"]?["summoner"] as JObject;
            if (summoner is null)
            {
                return null;
            }

            var profile = new OpggSummonerProfile();
            var entriesByKey = new Dictionary<(int SeasonId, string GameType), OpggSeasonTierEntry>();

            // Detailed past seasons (end + peak, Solo & Flex).
            foreach (var season in (summoner["previous_season_tiers"] as JArray) ?? new JArray())
            {
                var seasonId = (int?)season["season_id"];
                if (seasonId is null or <= 0)
                {
                    continue;
                }

                foreach (var rankEntry in (season["rank_entries"] as JArray) ?? new JArray())
                {
                    var gameType = ((string?)rankEntry["game_type"])?.Trim().ToUpperInvariant();
                    if (string.IsNullOrEmpty(gameType))
                    {
                        continue;
                    }

                    var endRank = ReadRankInfo(rankEntry["rank_info"]);
                    var peakRank = ReadRankInfo(rankEntry["high_rank_info"]);
                    if (endRank is null && peakRank is null)
                    {
                        continue;
                    }

                    var entry = new OpggSeasonTierEntry
                    {
                        OpggSeasonId = seasonId.Value,
                        GameType = gameType,
                        IsCurrentSeason = false,
                        EndRank = endRank,
                        PeakRank = peakRank,
                    };
                    entriesByKey[(seasonId.Value, gameType)] = entry;
                }
            }

            // Fallback past Solo/Duo list for any legacy season absent from previous_season_tiers.
            foreach (var prev in (summoner["previous_seasons"] as JArray) ?? new JArray())
            {
                var seasonId = (int?)prev["season_id"];
                if (seasonId is null or <= 0 || entriesByKey.ContainsKey((seasonId.Value, "SOLORANKED")))
                {
                    continue;
                }

                var endRank = ReadRankInfo(prev["tier_info"]);
                if (endRank is null)
                {
                    continue;
                }

                entriesByKey[(seasonId.Value, "SOLORANKED")] = new OpggSeasonTierEntry
                {
                    OpggSeasonId = seasonId.Value,
                    GameType = "SOLORANKED",
                    IsCurrentSeason = false,
                    EndRank = endRank,
                };
            }

            // Current season peaks (Solo & Flex).
            if (summoner["current_season_high_tiers"] is JObject currentHigh)
            {
                var currentId = (int?)currentHigh["season_id"];
                if (currentId is > 0)
                {
                    profile.CurrentOpggSeasonId = currentId;

                    foreach (var rankEntry in (currentHigh["rank_entries"] as JArray) ?? new JArray())
                    {
                        var gameType = ((string?)rankEntry["game_type"])?.Trim().ToUpperInvariant();
                        var peakRank = ReadRankInfo(rankEntry["high_rank_info"]);
                        if (string.IsNullOrEmpty(gameType) || peakRank is null)
                        {
                            continue;
                        }

                        entriesByKey[(currentId.Value, gameType)] = new OpggSeasonTierEntry
                        {
                            OpggSeasonId = currentId.Value,
                            GameType = gameType,
                            IsCurrentSeason = true,
                            PeakRank = peakRank,
                        };
                    }
                }
            }

            profile.Seasons = entriesByKey.Values.OrderByDescending(x => x.OpggSeasonId).ToList();

            // Current season W/L per queue.
            foreach (var stat in (summoner["league_stats"] as JArray) ?? new JArray())
            {
                var gameType = ((string?)stat["game_type"])?.Trim().ToUpperInvariant();
                var win = (int?)stat["win"];
                var lose = (int?)stat["lose"];
                if (!string.IsNullOrEmpty(gameType) && (win is > 0 || lose is > 0))
                {
                    profile.CurrentQueueRecords[gameType] = (win ?? 0, lose ?? 0);
                }
            }

            // Most played champions of the current season.
            if (summoner["most_champions"] is JObject most)
            {
                profile.CurrentOpggSeasonId ??= (int?)most["season_id"];
                foreach (var champ in (most["champion_stats"] as JArray) ?? new JArray())
                {
                    var id = (int?)champ["id"] ?? 0;
                    var name = ((string?)champ["champion_name"])?.Trim() ?? string.Empty;
                    var play = (int?)champ["play"] ?? 0;
                    if (id <= 0 || string.IsNullOrEmpty(name) || play <= 0)
                    {
                        continue;
                    }

                    profile.MostChampions.Add(new OpggChampionStat
                    {
                        ChampionId = id,
                        ChampionName = name,
                        Games = play,
                        Wins = (int?)champ["win"] ?? 0,
                        Losses = (int?)champ["lose"] ?? 0,
                    });
                }

                profile.MostChampions = profile.MostChampions
                    .OrderByDescending(x => x.Games)
                    .ThenByDescending(x => x.Wins)
                    .ToList();
            }

            if (summoner["ladder_rank"] is JObject ladder)
            {
                profile.LadderRank = (int?)ladder["rank"];
                profile.LadderTotal = (int?)ladder["total"];
            }

            return profile;
        }

        /// <inheritdoc />
        public async Task<OpggSummonerProfile?> GetSummonerProfile(string gameName, string tagLine, CancellationToken cancellationToken)
        {
            var body = JsonConvert.SerializeObject(new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "tools/call",
                @params = new
                {
                    name = "lol_get_summoner_profile",
                    arguments = new
                    {
                        game_name = gameName,
                        tag_line = tagLine,
                        region = Region,
                        client_app = "GameOn-API",
                        desired_output_fields = ProfileFields,
                    },
                },
            });

            var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
            request.Headers.Add("Accept", "application/json, text/event-stream");

            var envelope = await RunRequest<JObject>(this.client, request, cancellationToken);
            if (envelope is null)
            {
                return null;
            }

            // MCP returns a JSON-RPC error (e.g. -32600 "Summoner not found") when the Riot ID does not exist on OP.GG.
            if (envelope["error"] is not null || (bool?)envelope["result"]?["isError"] == true)
            {
                return null;
            }

            var text = (string?)envelope["result"]?["content"]?.FirstOrDefault()?["text"];
            var parsed = OpggMcpNotationParser.Parse(text);
            return FromPayload(parsed);
        }

        private static OpggRankInfo? ReadRankInfo(JToken? token)
        {
            if (token is not JObject obj)
            {
                return null;
            }

            var tier = ((string?)obj["tier"])?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(tier))
            {
                return null;
            }

            DateTime? recordedAtUtc = null;
            var rawDate = (string?)obj["created_at"];
            if (!string.IsNullOrWhiteSpace(rawDate)
                && DateTimeOffset.TryParse(rawDate, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var dto))
            {
                recordedAtUtc = dto.UtcDateTime;
            }

            return new OpggRankInfo
            {
                Tier = tier,
                Division = (int?)obj["division"],
                Lp = (int?)obj["lp"],
                Wins = (int?)obj["win"],
                Losses = (int?)obj["lose"],
                RecordedAtUtc = recordedAtUtc,
            };
        }
    }
}
