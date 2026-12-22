// <copyright file="CommunityDragonSkinService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.CommunityDragon.Implementations
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.External.Common;
    using GameOn.External.CommunityDragon.Interfaces;
    using GameOn.External.CommunityDragon.Models.DTOs;

    /// <summary>
    /// CommunityDragonSkinService class. The file weighs 6 MB: its caller keeps the answer.
    /// </summary>
    public class CommunityDragonSkinService : HttpServiceBase, ICommunityDragonSkinService
    {
        private readonly HttpClient client;

        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityDragonSkinService"/> class.
        /// </summary>
        /// <param name="client"><see cref="HttpClient"/>.</param>
        public CommunityDragonSkinService(HttpClient client)
        {
            this.client = client;
        }

        /// <inheritdoc/>
        public async Task<IReadOnlyDictionary<int, string>> GetRarities(CancellationToken cancellationToken)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "https://raw.communitydragon.org/latest/plugins/rcp-be-lol-game-data/global/default/v1/skins.json");
            var skins = await RunRequest<Dictionary<string, CommunityDragonSkinDto>>(this.client, request, cancellationToken);
            return (skins?.Values ?? Enumerable.Empty<CommunityDragonSkinDto>())
                .Where(x => x.Id > 0 && !string.IsNullOrEmpty(x.Rarity))
                .GroupBy(x => x.Id)
                .ToDictionary(x => x.Key, x => x.First().Rarity!);
        }
    }
}
