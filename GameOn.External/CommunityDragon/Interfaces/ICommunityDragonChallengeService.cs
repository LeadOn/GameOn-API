// <copyright file="ICommunityDragonChallengeService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.CommunityDragon.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// ICommunityDragonChallengeService interface.
    /// </summary>
    public interface ICommunityDragonChallengeService
    {
        /// <summary>
        /// Gets the French name of every title, keyed by the item ID challenges-v1 gives as a player's title.
        /// </summary>
        /// <param name="cancellationToken">Token to stop all async execution.</param>
        /// <returns>Title names, by item ID.</returns>
        Task<IReadOnlyDictionary<string, string>> GetTitleNames(CancellationToken cancellationToken);
    }
}
