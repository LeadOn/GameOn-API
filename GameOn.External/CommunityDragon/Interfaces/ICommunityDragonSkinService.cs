// <copyright file="ICommunityDragonSkinService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.CommunityDragon.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// ICommunityDragonSkinService interface.
    /// </summary>
    public interface ICommunityDragonSkinService
    {
        /// <summary>
        /// The client's rarity of every skin (kNoRarity, kEpic, kLegendary, kMythic…), which Data Dragon does not carry.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Rarity by skin ID (champion key × 1000 + skin number).</returns>
        Task<IReadOnlyDictionary<int, string>> GetRarities(CancellationToken cancellationToken);
    }
}
