// <copyright file="PokelolProfile.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Domain
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What PokeLoL knows about a player beyond their runs: the skins they own, which only the League
    /// client on their own computer can tell (Riot's public API does not), and the rules they last used.
    /// </summary>
    public class PokelolProfile
    {
        /// <summary>
        /// Gets or sets the GameOn! player ID (also the key).
        /// </summary>
        public int PlayerId { get; set; }

        /// <summary>
        /// Gets or sets the owned skins as JSON: champion key to the skin numbers owned, base skin excluded.
        /// Null until the local bridge has read the League client once.
        /// </summary>
        public string? OwnedSkins { get; set; }

        /// <summary>
        /// Gets or sets the PUUID the owned skins were read for.
        /// </summary>
        public string? OwnedSkinsPuuid { get; set; }

        /// <summary>
        /// Gets or sets when the owned skins were last read (UTC).
        /// </summary>
        public DateTime? OwnedSkinsUpdatedOn { get; set; }

        /// <summary>
        /// Gets or sets the keys of the champions owned, as a JSON list, read with the skins and for the same account.
        /// Null until a desktop app that reads them has sent them.
        /// </summary>
        public string? OwnedChampions { get; set; }

        /// <summary>
        /// Gets or sets the rules last used to create a run, as JSON, offered again for the next one.
        /// </summary>
        public string? DefaultRules { get; set; }

        /// <summary>
        /// Gets or sets the player.
        /// </summary>
        [JsonIgnore]
        public virtual Player Player { get; set; } = null!;
    }
}
