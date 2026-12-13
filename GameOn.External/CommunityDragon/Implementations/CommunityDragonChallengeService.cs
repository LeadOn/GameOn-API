// <copyright file="CommunityDragonChallengeService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.CommunityDragon.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.External.Common;
    using GameOn.External.CommunityDragon.Interfaces;
    using GameOn.External.CommunityDragon.Models.DTOs;

    /// <summary>
    /// CommunityDragonChallengeService class.
    /// </summary>
    public class CommunityDragonChallengeService : HttpServiceBase, ICommunityDragonChallengeService
    {
        // Titles only move on patch day: the 650 kB file is read once a day for the whole process.
        private static readonly SemaphoreSlim CacheLock = new SemaphoreSlim(1, 1);
        private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

        private static IReadOnlyDictionary<string, string>? cachedTitles;
        private static DateTime cachedOn = DateTime.MinValue;

        private readonly HttpClient client;

        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityDragonChallengeService"/> class.
        /// </summary>
        /// <param name="client"><see cref="HttpClient"/>.</param>
        public CommunityDragonChallengeService(HttpClient client)
        {
            this.client = client;
        }

        /// <inheritdoc/>
        public async Task<IReadOnlyDictionary<string, string>> GetTitleNames(CancellationToken cancellationToken)
        {
            if (cachedTitles is not null && DateTime.UtcNow - cachedOn < CacheDuration)
            {
                return cachedTitles;
            }

            await CacheLock.WaitAsync(cancellationToken);

            try
            {
                if (cachedTitles is not null && DateTime.UtcNow - cachedOn < CacheDuration)
                {
                    return cachedTitles;
                }

                var request = new HttpRequestMessage(HttpMethod.Get, "https://raw.communitydragon.org/latest/plugins/rcp-be-lol-game-data/global/fr_fr/v1/challenges.json");
                var challenges = await RunRequest<CommunityDragonChallengesDto>(this.client, request, cancellationToken);

                cachedTitles = (challenges?.Titles.Values ?? Enumerable.Empty<CommunityDragonTitleDto>())
                    .Where(x => x.ItemId > 0 && !string.IsNullOrWhiteSpace(x.Name))
                    .GroupBy(x => x.ItemId.ToString(CultureInfo.InvariantCulture))
                    .ToDictionary(x => x.Key, x => x.First().Name!.Trim());

                cachedOn = DateTime.UtcNow;

                return cachedTitles;
            }
            finally
            {
                CacheLock.Release();
            }
        }
    }
}
