// <copyright file="LoLHomeRankSnapshot.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Home.Services
{
    /// <summary>
    /// Minimal snapshot fields needed to compute weekly and daily LP deltas on the League home page.
    /// </summary>
    /// <param name="PlayerId">Account ID.</param>
    /// <param name="QueueType">Ranked queue type.</param>
    /// <param name="Tier">Tier.</param>
    /// <param name="Rank">Division.</param>
    /// <param name="LeaguePoints">LP.</param>
    /// <param name="Wins">Win counter.</param>
    /// <param name="Losses">Loss counter.</param>
    /// <param name="CreatedOn">Timestamp (UTC).</param>
    /// <param name="SeasonId">Season ID, when known.</param>
    public record LoLHomeRankSnapshot(
        int PlayerId,
        string QueueType,
        string Tier,
        string Rank,
        int LeaguePoints,
        int Wins,
        int Losses,
        DateTime CreatedOn,
        int? SeasonId);
}
