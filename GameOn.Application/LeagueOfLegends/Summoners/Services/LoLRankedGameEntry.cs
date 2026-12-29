// <copyright file="LoLRankedGameEntry.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Services
{
    /// <summary>
    /// Minimal projection of one tracked ranked game played by an account, used to derive per-queue and per-split
    /// main champion stats from JungleDiff's own match history.
    /// </summary>
    /// <param name="QueueType">The ranked queue (<c>RANKED_SOLO_5x5</c> or <c>RANKED_FLEX_SR</c>).</param>
    /// <param name="ChampionId">Riot's numeric champion ID.</param>
    /// <param name="ChampionName">Champion name as recorded on the match participant.</param>
    /// <param name="Win">Whether the account won the game.</param>
    /// <param name="GameStart">When the game started (UTC).</param>
    public record LoLRankedGameEntry(string QueueType, int ChampionId, string ChampionName, bool Win, DateTime GameStart);
}
