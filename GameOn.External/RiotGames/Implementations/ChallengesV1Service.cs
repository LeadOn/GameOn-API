// <copyright file="ChallengesV1Service.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Implementations
{
    using GameOn.External.Common;
    using GameOn.External.RiotGames.Interfaces;
    using GameOn.External.RiotGames.Models.DTOs;

    /// <summary>
    /// ChallengesV1Service class.
    /// </summary>
    public class ChallengesV1Service : HttpServiceBase, IChallengesService
    {
        private readonly HttpClient client;

        /// <summary>
        /// Initializes a new instance of the <see cref="ChallengesV1Service"/> class.
        /// </summary>
        /// <param name="client"><see cref="HttpClient"/>.</param>
        public ChallengesV1Service(HttpClient client)
        {
            this.client = client;
        }

        /// <inheritdoc/>
        public async Task<ChallengePlayerDataDto?> GetPlayerData(string puuid, CancellationToken cancellationToken)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"https://{Environment.GetEnvironmentVariable("RIOT_GAMES_SUMMONER_API_ROUTE")}/lol/challenges/v1/player-data/{puuid}?api_key={Environment.GetEnvironmentVariable("RIOT_GAMES_API_KEY")}");
            return await RunRequest<ChallengePlayerDataDto>(this.client, request, cancellationToken);
        }
    }
}
