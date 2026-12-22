// <copyright file="PokelolErrorCodes.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    /// <summary>
    /// The machine-readable codes a PokeLoL refusal carries beside its French message (<c>{ message, code }</c>), so a
    /// front tells refusals apart without reading the text. A refusal without a code of its own gets the one of its
    /// status (<see cref="ForStatus"/>). These values are a contract: never rename one.
    /// </summary>
    public static class PokelolErrorCodes
    {
        /// <summary>
        /// A rule refused the action (400).
        /// </summary>
        public const string Refused = "refused";

        /// <summary>
        /// The player is not signed in or unknown (401).
        /// </summary>
        public const string Unauthenticated = "unauthenticated";

        /// <summary>
        /// Not allowed (403).
        /// </summary>
        public const string Forbidden = "forbidden";

        /// <summary>
        /// Not found (404).
        /// </summary>
        public const string NotFound = "not_found";

        /// <summary>
        /// A conflict without a code of its own (409).
        /// </summary>
        public const string Conflict = "conflict";

        /// <summary>
        /// A source the engine needs is down for now (503): try again later.
        /// </summary>
        public const string Unavailable = "unavailable";

        /// <summary>
        /// PokeLoL is closed for now (404).
        /// </summary>
        public const string Closed = "closed";

        /// <summary>
        /// PokeLoL is open, but not to this caller: no admin gave them access, or nobody is signed in (404).
        /// </summary>
        public const string NoAccess = "no_access";

        /// <summary>
        /// The run does not exist (404).
        /// </summary>
        public const string RunNotFound = "run_not_found";

        /// <summary>
        /// The action named is not one the API knows (404): an older API, or a typo.
        /// </summary>
        public const string UnknownAction = "unknown_action";

        /// <summary>
        /// The run belongs to someone else (403).
        /// </summary>
        public const string NotOwner = "not_owner";

        /// <summary>
        /// The run changed since it was read (409): a game, an action, a sync. Nothing was saved; read it again.
        /// </summary>
        public const string RunChanged = "run_changed";

        /// <summary>
        /// Another run is already played in that queue (409).
        /// </summary>
        public const string QueueTaken = "queue_taken";

        /// <summary>
        /// Nothing to undo (409).
        /// </summary>
        public const string NothingToUndo = "nothing_to_undo";

        /// <summary>
        /// The player has no Riot ID yet (409).
        /// </summary>
        public const string RiotIdMissing = "riot_id_missing";

        /// <summary>
        /// The League client is signed in on an account that is not the player's (409).
        /// </summary>
        public const string WrongAccount = "wrong_account";

        /// <summary>
        /// The code of a refusal that has none of its own.
        /// </summary>
        /// <param name="statusCode">HTTP status.</param>
        /// <returns>The code.</returns>
        public static string ForStatus(int statusCode) => statusCode switch
        {
            401 => Unauthenticated,
            403 => Forbidden,
            404 => NotFound,
            409 => Conflict,
            503 => Unavailable,
            _ => Refused,
        };
    }
}
