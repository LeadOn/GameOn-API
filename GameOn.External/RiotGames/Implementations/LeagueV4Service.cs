// <copyright file="LeagueV4Service.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External.RiotGames.Implementations
{
    using GameOn.External.Common;
    using GameOn.External.RiotGames.Interfaces;
    using GameOn.External.RiotGames.Models.DTOs;

    /// <summary>
    /// LeagueV4Service class.
    /// </summary>
    public class LeagueV4Service : HttpServiceBase, ILeagueService
    {
        private readonly HttpClient client;

        /// <summary>
        /// Initializes a new instance of the <see cref="LeagueV4Service"/> class.
        /// </summary>
        /// <param name="client"><see cref="HttpClient"/>.</param>
        public LeagueV4Service(HttpClient client)
        {
            this.client = client;
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<LeagueEntryDto>> GetLeagueEntries(string puuid, CancellationToken cancellationToken)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"https://{Environment.GetEnvironmentVariable("RIOT_GAMES_SUMMONER_API_ROUTE")}/lol/league/v4/entries/by-puuid/{puuid}?api_key={Environment.GetEnvironmentVariable("RIOT_GAMES_API_KEY")}");
#pragma warning disable CS8603 // Possible null reference return.
            return await RunRequest<IEnumerable<LeagueEntryDto>>(this.client, request, cancellationToken);
#pragma warning restore CS8603 // Possible null reference return.
        }

        /// <inheritdoc/>
        public async Task<LeagueListDto?> GetApexLeague(string queue, string tier, CancellationToken cancellationToken)
        {
            var league = tier.ToUpperInvariant() switch
            {
                "MASTER" => "masterleagues",
                "GRANDMASTER" => "grandmasterleagues",
                "CHALLENGER" => "challengerleagues",
                _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, "Not an apex tier."),
            };

            var request = new HttpRequestMessage(HttpMethod.Get, $"https://{Environment.GetEnvironmentVariable("RIOT_GAMES_SUMMONER_API_ROUTE")}/lol/league/v4/{league}/by-queue/{Uri.EscapeDataString(queue)}?api_key={Environment.GetEnvironmentVariable("RIOT_GAMES_API_KEY")}");
            return await RunRequest<LeagueListDto>(this.client, request, cancellationToken);
        }
    }
}
