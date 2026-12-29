// <copyright file="OpggMcpNotationParserTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Ranked
{
    using GameOn.External.OpGg.Implementations;
    using Xunit;

    /// <summary>
    /// Tests for <see cref="OpggMcpNotationParser"/> and <see cref="OpggSummonerService.FromPayload"/>.
    /// </summary>
    public class OpggMcpNotationParserTests
    {
        /// <summary>
        /// Parses OP.GG MCP's compact class-constructor notation with dynamic variant names and extracts seasons,
        /// peaks, queue W/L records, most played champions and ladder rank.
        /// </summary>
        [Fact]
        public void ParseAndFromPayload_HandlesCompactClassNotationAndVariants()
        {
            const string payload = """
                class Root: data,_field_diagnostics
                class Data: summoner
                class Summoner: previous_seasons,previous_season_tiers,current_season_high_tiers,league_stats,most_champions,ladder_rank
                class PreviousSeason: season_id,tier_info
                class TierInfo: tier,division,lp
                class SeasonTier: season_id,rank_entries
                class RankEntrie: game_type,rank_info,high_rank_info
                class RankEntrie1: game_type,rank_info
                class RankEntrie2: game_type,high_rank_info
                class RankInfo: tier,division,lp,win,lose,created_at
                class RankInfo1: tier,lp,created_at
                class CurrentHigh: season_id,rank_entries
                class LeagueStat: game_type,win,lose
                class MostChampions: season_id,champion_stats
                class ChampionStat: id,champion_name,play,win,lose
                class LadderRank: rank,total
                class FieldDiag: missing

                Root(Data(Summoner(
                    [PreviousSeason(3,TierInfo("DIAMOND",null,0)),PreviousSeason(31,TierInfo("EMERALD",2,45))],
                    [
                        SeasonTier(31,[
                            RankEntrie("SOLORANKED",RankInfo("EMERALD",2,45,110,98,"2026-01-08T08:50:00+09:00"),RankInfo("DIAMOND",4,22,80,60,"2025-03-15T18:00:00+09:00")),
                            RankEntrie1("FLEXRANKED",RankInfo("PLATINUM",1,75,30,25,"2026-01-07T15:00:00+09:00"))
                        ]),
                        SeasonTier(4,[
                            RankEntrie1("SOLORANKED",RankInfo1("PLATINUM",0,"2014-11-11T00:00:00+09:00"))
                        ])
                    ],
                    CurrentHigh(33,[
                        RankEntrie2("SOLORANKED",RankInfo("DIAMOND",3,64,null,null,"2026-06-10T12:00:00+09:00"))
                    ]),
                    [LeagueStat("SOLORANKED",142,128),LeagueStat("FLEXRANKED",18,12)],
                    MostChampions(33,[
                        ChampionStat(64,"Lee Sin",42,24,18),
                        ChampionStat(103,"Ahri",87,51,36)
                    ]),
                    LadderRank(12345,2500000)
                )),FieldDiag([]))
                """;

            var token = OpggMcpNotationParser.Parse(payload);
            var profile = OpggSummonerService.FromPayload(token);

            Assert.NotNull(profile);
            Assert.Equal(33, profile!.CurrentOpggSeasonId);
            Assert.Equal(12345, profile.LadderRank);
            Assert.Equal(2500000, profile.LadderTotal);

            // Seasons: S33 Solo peak, S31 Solo (end+peak), S31 Flex (end), S4 Solo (end, null division), S3 Solo (fallback from previous_seasons).
            Assert.Equal(5, profile.Seasons.Count);

            var s33Solo = Assert.Single(profile.Seasons, x => x.OpggSeasonId == 33 && x.GameType == "SOLORANKED");
            Assert.True(s33Solo.IsCurrentSeason);
            Assert.Null(s33Solo.EndRank);
            Assert.Equal("DIAMOND", s33Solo.PeakRank!.Tier);
            Assert.Equal(3, s33Solo.PeakRank.Division);
            Assert.Equal(64, s33Solo.PeakRank.Lp);
            Assert.Equal(new DateTime(2026, 6, 10, 3, 0, 0, DateTimeKind.Utc), s33Solo.PeakRank.RecordedAtUtc);

            var s31Solo = Assert.Single(profile.Seasons, x => x.OpggSeasonId == 31 && x.GameType == "SOLORANKED");
            Assert.False(s31Solo.IsCurrentSeason);
            Assert.Equal("EMERALD", s31Solo.EndRank!.Tier);
            Assert.Equal(2, s31Solo.EndRank.Division);
            Assert.Equal(110, s31Solo.EndRank.Wins);
            Assert.Equal(98, s31Solo.EndRank.Losses);
            Assert.Equal("DIAMOND", s31Solo.PeakRank!.Tier);
            Assert.Equal(new DateTime(2025, 3, 15, 9, 0, 0, DateTimeKind.Utc), s31Solo.PeakRank.RecordedAtUtc);

            // S3 came from previous_seasons fallback (S31 was NOT duplicated by previous_seasons).
            var s3Solo = Assert.Single(profile.Seasons, x => x.OpggSeasonId == 3 && x.GameType == "SOLORANKED");
            Assert.Equal("DIAMOND", s3Solo.EndRank!.Tier);
            Assert.Null(s3Solo.EndRank.Division);

            // Current queue W/L records.
            Assert.Equal((142, 128), profile.CurrentQueueRecords["SOLORANKED"]);
            Assert.Equal((18, 12), profile.CurrentQueueRecords["FLEXRANKED"]);

            // Most played champions sorted descending by games (Ahri 87 before Lee Sin 42).
            Assert.Equal(2, profile.MostChampions.Count);
            Assert.Equal("Ahri", profile.MostChampions[0].ChampionName);
            Assert.Equal(103, profile.MostChampions[0].ChampionId);
            Assert.Equal(87, profile.MostChampions[0].Games);
            Assert.Equal(51, profile.MostChampions[0].Wins);
        }

        /// <summary>
        /// Plain JSON payloads and escaped strings also parse cleanly.
        /// </summary>
        [Fact]
        public void Parse_SupportsPlainJsonAndEscapedStrings()
        {
            const string json = """
                {
                  "data": {
                    "summoner": {
                      "most_champions": {
                        "season_id": 33,
                        "champion_stats": [
                          { "id": 121, "champion_name": "Kha'Zix", "play": 20, "win": 13, "lose": 7 }
                        ]
                      }
                    }
                  }
                }
                """;

            var profile = OpggSummonerService.FromPayload(OpggMcpNotationParser.Parse(json));
            Assert.NotNull(profile);
            var main = Assert.Single(profile!.MostChampions);
            Assert.Equal("Kha'Zix", main.ChampionName);

            const string escaped = """
                class Wrap: label,flag,neg
                Wrap("Line1\n\"Quoted\" \\ \u00e9",false,-42.5)
                """;
            var parsed = OpggMcpNotationParser.Parse(escaped);
            Assert.NotNull(parsed);
            Assert.Equal("Line1\n\"Quoted\" \\ é", (string?)parsed!["label"]);
            Assert.Equal(false, (bool?)parsed["flag"]);
            Assert.Equal(-42.5, (double?)parsed["neg"]);
        }

        /// <summary>
        /// Empty or missing summoner payloads return null safely.
        /// </summary>
        [Fact]
        public void ParseAndFromPayload_ReturnNullOnEmptyOrMissingSummoner()
        {
            Assert.Null(OpggMcpNotationParser.Parse(null));
            Assert.Null(OpggMcpNotationParser.Parse("   "));
            Assert.Null(OpggSummonerService.FromPayload(OpggMcpNotationParser.Parse("{}")));
        }
    }
}
