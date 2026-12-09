// <copyright file="LoLCustomGameImportPolicy.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Services
{
    using System.Text.RegularExpressions;

    /// <summary>
    /// What happens to a game already stored when a custom game with the same match ID is imported.
    /// </summary>
    public enum LoLCustomGameReplacement
    {
        /// <summary>
        /// The import rewrites the stored game.
        /// </summary>
        Replace,

        /// <summary>
        /// The stored game stays as it is and the import answers that it skipped.
        /// </summary>
        KeepStored,

        /// <summary>
        /// The stored game is a matchmade one, which match-v5 serves: the import is refused.
        /// </summary>
        RefuseMatchmade,
    }

    /// <summary>
    /// The rules a custom game import obeys, kept pure so they can be tested: a custom game comes from
    /// the League client, which is the player's word, and must never cost data already stored.
    /// </summary>
    public static partial class LoLCustomGameImportPolicy
    {
        /// <summary>
        /// The first queue ID Riot gives a custom lobby. Riot does not document them; every custom
        /// queue seen so far (3100, 3110, 3130, 3140) is above it, and every matchmade queue below.
        /// </summary>
        public const int FirstCustomQueueId = 3000;

        /// <summary>
        /// True for a queue a custom lobby can carry: 0 (older clients) or a custom queue ID.
        /// </summary>
        /// <param name="queueId">The queue ID.</param>
        /// <returns>Whether the queue is a custom one.</returns>
        public static bool IsCustomQueue(int? queueId) => queueId is null or <= 0 or >= FirstCustomQueueId;

        /// <summary>
        /// True for a Riot platform ID (EUW1, NA1, KR…), which becomes part of the match ID.
        /// </summary>
        /// <param name="platformId">The platform ID sent.</param>
        /// <returns>Whether it is usable.</returns>
        public static bool IsValidPlatform(string? platformId) => platformId is not null && PlatformPattern().IsMatch(platformId);

        /// <summary>
        /// Decides what an import does to the game already stored under its match ID. A matchmade game
        /// is never replaced from the client (match-v5's data is richer); a stored timeline is never
        /// dropped; and a player's copy only replaces the stored one when it brings the timeline that
        /// one lacks, or fills an empty stub. An admin's copy replaces anything else.
        /// </summary>
        /// <param name="fromPlayer">True when a player sent it from their client, false for an admin.</param>
        /// <param name="storedQueueId">The stored game's queue.</param>
        /// <param name="storedParticipants">How many participants are stored.</param>
        /// <param name="storedFrames">How many timeline frames are stored.</param>
        /// <param name="bringsTimeline">True when the import carries a timeline.</param>
        /// <returns>The decision.</returns>
        public static LoLCustomGameReplacement Decide(bool fromPlayer, int? storedQueueId, int storedParticipants, int storedFrames, bool bringsTimeline)
        {
            if (!IsCustomQueue(storedQueueId))
            {
                return LoLCustomGameReplacement.RefuseMatchmade;
            }

            var losesTimeline = storedFrames > 0 && !bringsTimeline;
            var addsNothing = fromPlayer && storedParticipants > 0 && (storedFrames > 0 || !bringsTimeline);
            return losesTimeline || addsNothing ? LoLCustomGameReplacement.KeepStored : LoLCustomGameReplacement.Replace;
        }

        [GeneratedRegex("^[A-Za-z0-9]{2,10}$")]
        private static partial Regex PlatformPattern();
    }
}
