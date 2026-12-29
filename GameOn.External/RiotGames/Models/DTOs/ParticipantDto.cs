// <copyright file="ParticipantDto.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Models.DTOs
{
    using Newtonsoft.Json;

    /// <summary>
    /// ParticipantDto class.
    /// </summary>
    public class ParticipantDto
    {
        /// <summary>
        /// Gets or sets All In Pings.
        /// </summary>
        [JsonProperty("allInPings")]
        public int AllInPings { get; set; }

        /// <summary>
        /// Gets or sets Assist me pings.
        /// </summary>
        [JsonProperty("assistMePings")]
        public int AssistMePings { get; set; }

        /// <summary>
        /// Gets or sets assists.
        /// </summary>
        [JsonProperty("assists")]
        public int Assists { get; set; }

        /// <summary>
        /// Gets or sets bait pings.
        /// </summary>
        [JsonProperty("baitPings")]
        public int BaitPings { get; set; }

        /// <summary>
        /// Gets or sets baron kills.
        /// </summary>
        [JsonProperty("baronKills")]
        public int BaronKills { get; set; }

        /// <summary>
        /// Gets or sets basic pings.
        /// </summary>
        [JsonProperty("basicPings")]
        public int BasicPings { get; set; }

        /// <summary>
        /// Gets or sets bounty level. Riot stopped returning this field on match-v5 in 2025,
        /// so it stays at 0 on every game imported since: never rank anything on it.
        /// </summary>
        [JsonProperty("bountyLevel")]
        public int BountyLevel { get; set; }

        /// <summary>
        /// Gets or sets danger pings.
        /// </summary>
        [JsonProperty("dangerPings")]
        public int DangerPings { get; set; }

        /// <summary>
        /// Gets or sets enemy missing pings.
        /// </summary>
        [JsonProperty("enemyMissingPings")]
        public int EnemyMissingPings { get; set; }

        /// <summary>
        /// Gets or sets enemy vision pings.
        /// </summary>
        [JsonProperty("enemyVisionPings")]
        public int EnemyVisionPings { get; set; }

        /// <summary>
        /// Gets or sets hold pings.
        /// </summary>
        [JsonProperty("holdPings")]
        public int HoldPings { get; set; }

        /// <summary>
        /// Gets or sets need vision pings.
        /// </summary>
        [JsonProperty("needVisionPings")]
        public int NeedVisionPings { get; set; }

        /// <summary>
        /// Gets or sets on my way pings.
        /// </summary>
        [JsonProperty("onMyWayPings")]
        public int OnMyWayPings { get; set; }

        /// <summary>
        /// Gets or sets push pings.
        /// </summary>
        [JsonProperty("pushPings")]
        public int PushPings { get; set; }

        /// <summary>
        /// Gets or sets vision cleared pings.
        /// </summary>
        [JsonProperty("visionClearedPings")]
        public int VisionClearedPings { get; set; }

        /// <summary>
        /// Gets or sets Champ experience.
        /// </summary>
        [JsonProperty("champExperience")]
        public int ChampExperience { get; set; }

        /// <summary>
        /// Gets or sets champ level.
        /// </summary>
        [JsonProperty("champLevel")]
        public int ChampLevel { get; set; }

        /// <summary>
        /// Gets or sets champion ID.
        /// </summary>
        [JsonProperty("championId")]
        public int ChampionId { get; set; }

        /// <summary>
        /// Gets or sets championName.
        /// </summary>
        [JsonProperty("championName")]
        public string ChampionName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets command Pings.
        /// </summary>
        [JsonProperty("commandPings")]
        public int CommandPings { get; set; }

        /// <summary>
        /// Gets or sets champion transform.
        /// </summary>
        [JsonProperty("championTransform")]
        public int ChampionTransform { get; set; }

        /// <summary>
        /// Gets or sets consumables purchased.
        /// </summary>
        [JsonProperty("consumablesPurchased")]
        public int ConsumablesPurchased { get; set; }

        /// <summary>
        /// Gets or sets Participant PUUID.
        /// </summary>
        [JsonProperty("puuid")]
        public string Puuid { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets Riot ID Game Name.
        /// </summary>
        [JsonProperty("riotIdGameName")]
        public string RiotIdGameName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets Riot ID Tag Line.
        /// </summary>
        [JsonProperty("riotIdTagline")]
        public string RiotIdTagLine { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets Team ID.
        /// </summary>
        [JsonProperty("teamId")]
        public int TeamId { get; set; }

        /// <summary>
        /// Gets or sets kills.
        /// </summary>
        [JsonProperty("kills")]
        public int Kills { get; set; }

        /// <summary>
        /// Gets or sets Deaths.
        /// </summary>
        [JsonProperty("deaths")]
        public int Deaths { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether game has been won.
        /// </summary>
        [JsonProperty("win")]
        public bool Win { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game ended in an early surrender (remake) for this participant.
        /// </summary>
        [JsonProperty("gameEndedInEarlySurrender")]
        public bool GameEndedInEarlySurrender { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the game ended in a surrender, whichever team gave up; false on
        /// a game stored before 2026-12-29.
        /// </summary>
        [JsonProperty("gameEndedInSurrender")]
        public bool GameEndedInSurrender { get; set; }

        /// <summary>
        /// Gets or sets Item 0.
        /// </summary>
        [JsonProperty("item0")]
        public int Item0 { get; set; }

        /// <summary>
        /// Gets or sets Item 1.
        /// </summary>
        [JsonProperty("item1")]
        public int Item1 { get; set; }

        /// <summary>
        /// Gets or sets Item 2.
        /// </summary>
        [JsonProperty("item2")]
        public int Item2 { get; set; }

        /// <summary>
        /// Gets or sets Item 3.
        /// </summary>
        [JsonProperty("item3")]
        public int Item3 { get; set; }

        /// <summary>
        /// Gets or sets Item 4.
        /// </summary>
        [JsonProperty("item4")]
        public int Item4 { get; set; }

        /// <summary>
        /// Gets or sets Item 5.
        /// </summary>
        [JsonProperty("item5")]
        public int Item5 { get; set; }

        /// <summary>
        /// Gets or sets Item 6.
        /// </summary>
        [JsonProperty("item6")]
        public int Item6 { get; set; }

        /// <summary>
        /// Gets or sets the role-bound item: since the 2026 role quests, the item a completed quest moves out of the
        /// six slots (a bot laner's boots). 0 when there is none, and on games stored before it was kept.
        /// </summary>
        [JsonProperty("roleBoundItem")]
        public int RoleBoundItem { get; set; }

        /// <summary>
        /// Gets or sets the first summoner spell (0 on games stored before spells were kept).
        /// </summary>
        [JsonProperty("summoner1Id")]
        public int Summoner1Id { get; set; }

        /// <summary>
        /// Gets or sets the second summoner spell.
        /// </summary>
        [JsonProperty("summoner2Id")]
        public int Summoner2Id { get; set; }

        /// <summary>
        /// Gets or sets the team position (TOP, JUNGLE, MIDDLE, BOTTOM, UTILITY), Riot's most reliable inferred role.
        /// </summary>
        [JsonProperty("teamPosition")]
        public string TeamPosition { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the individual position, a less reliable role heuristic than <see cref="TeamPosition"/>.
        /// </summary>
        [JsonProperty("individualPosition")]
        public string IndividualPosition { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vision score.
        /// </summary>
        [JsonProperty("visionScore")]
        public int VisionScore { get; set; }

        /// <summary>
        /// Gets or sets the Riot-computed derived challenge stats (KDA, kill participation, ...). Null on some remakes/older matches.
        /// Named distinctly from "Challenges" because LoLGameParticipant (which extends this DTO) uses that name
        /// for its navigation to the persisted LoLGameParticipantChallenge mirror entity.
        /// </summary>
        [JsonProperty("challenges")]
        public ChallengesDto? RiotChallenges { get; set; }

        /// <summary>
        /// Gets or sets the runes as Riot serves them. Not persisted as such: flattened onto the participant's perk columns.
        /// </summary>
        [JsonProperty("perks")]
        public PerksDto? Perks { get; set; }
    }
}
