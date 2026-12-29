// <copyright file="LoLRankSnapshot.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Services
{
    /// <summary>
    /// One rank reading of an account, as <c>LeagueOfLegendsRankHistory</c> keeps it.
    /// </summary>
    /// <param name="QueueType">The queue.</param>
    /// <param name="Tier">The tier.</param>
    /// <param name="Rank">The division.</param>
    /// <param name="LeaguePoints">The LP.</param>
    /// <param name="CreatedOn">When it was read (UTC).</param>
    /// <param name="SeasonId">The split this reading belongs to, when stored.</param>
    /// <param name="Wins">Cumulative ranked wins in the queue at the time of the reading.</param>
    /// <param name="Losses">Cumulative ranked losses in the queue at the time of the reading.</param>
    public record LoLRankSnapshot(string QueueType, string Tier, string Rank, int LeaguePoints, DateTime CreatedOn, int? SeasonId = null, int Wins = 0, int Losses = 0);
}
