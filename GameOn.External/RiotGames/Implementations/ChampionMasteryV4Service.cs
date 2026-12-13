// <copyright file="ChampionMasteryV4Service.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Implementations
{
    using GameOn.External.Common;
    using GameOn.External.RiotGames.Interfaces;
    using GameOn.External.RiotGames.Models.DTOs;

    /// <summary>
    /// ChampionMasteryV4Service class.
    /// </summary>
    public class ChampionMasteryV4Service : HttpServiceBase, IChampionMasteryService
    {
        private readonly HttpClient client;

        /// <summary>
        /// Initializes a new instance of the <see cref="ChampionMasteryV4Service"/> class.
        /// </summary>
        /// <param name="client"><see cref="HttpClient"/>.</param>
        public ChampionMasteryV4Service(HttpClient client)
        {
            this.client = client;
        }

        /// <inheritdoc/>
        public async Task<IReadOnlyList<ChampionMasteryDto>> GetChampionMasteries(string puuid, CancellationToken cancellationToken)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"https://{Environment.GetEnvironmentVariable("RIOT_GAMES_SUMMONER_API_ROUTE")}/lol/champion-mastery/v4/champion-masteries/by-puuid/{puuid}?api_key={Environment.GetEnvironmentVariable("RIOT_GAMES_API_KEY")}");
            return await RunRequest<List<ChampionMasteryDto>>(this.client, request, cancellationToken) ?? new List<ChampionMasteryDto>();
        }
    }
}
