// <copyright file="DependencyInjection.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.External
{
    using GameOn.External.CommunityDragon.Implementations;
    using GameOn.External.CommunityDragon.Interfaces;
    using GameOn.External.DataDragon.Implementations;
    using GameOn.External.DataDragon.Interfaces;
    using GameOn.External.HenrikDev.Implementations;
    using GameOn.External.HenrikDev.Interfaces;
    using GameOn.External.HenrikDev.RateLimiting;
    using GameOn.External.Llm.Implementations;
    using GameOn.External.Llm.Interfaces;
    using GameOn.External.NetworkStorage.Implementations;
    using GameOn.External.NetworkStorage.Interfaces;
    using GameOn.External.OpGg.Implementations;
    using GameOn.External.OpGg.Interfaces;
    using GameOn.External.RiotGames.Implementations;
    using GameOn.External.RiotGames.Interfaces;
    using GameOn.External.RiotGames.RateLimiting;
    using GameOn.External.RiotUniverse.Implementations;
    using GameOn.External.RiotUniverse.Interfaces;
    using GameOn.External.ValorantApi.Implementations;
    using GameOn.External.ValorantApi.Interfaces;
    using Microsoft.Extensions.DependencyInjection;
    using Minio;

    /// <summary>
    /// Dependency Injection class.
    /// </summary>
    public static class DependencyInjection
    {
        /// <summary>
        /// Adds all external dependency injections.
        /// </summary>
        /// <param name="services">IServiceCollection object.</param>
        /// <returns>IServiceCollection.</returns>
        public static IServiceCollection AddExternal(this IServiceCollection services)
        {
            // Typed clients: the factory pools the connections and renews them, where a scoped HttpClient opened
            // fresh TCP and TLS connections for every request and job scope.
            // The Riot ones honour its 429 (see RiotRateLimitHandler), with a state shared like the key.
            services.AddSingleton(_ => new RiotRateLimitState());
            services.AddTransient<RiotRateLimitHandler>();
            services.AddHttpClient<IAccountService, AccountV1Service>().AddHttpMessageHandler<RiotRateLimitHandler>();
            services.AddHttpClient<ISummonerService, SummonerV4Service>().AddHttpMessageHandler<RiotRateLimitHandler>();
            services.AddHttpClient<ILeagueService, LeagueV4Service>().AddHttpMessageHandler<RiotRateLimitHandler>();
            services.AddHttpClient<IMatchService, MatchV5Service>().AddHttpMessageHandler<RiotRateLimitHandler>();
            services.AddHttpClient<IQueueService, QueueService>().AddHttpMessageHandler<RiotRateLimitHandler>();
            services.AddHttpClient<ISpectatorService, SpectatorV5Service>().AddHttpMessageHandler<RiotRateLimitHandler>();
            services.AddHttpClient<IChampionMasteryService, ChampionMasteryV4Service>().AddHttpMessageHandler<RiotRateLimitHandler>();
            services.AddHttpClient<IChallengesService, ChallengesV1Service>().AddHttpMessageHandler<RiotRateLimitHandler>();
            services.AddHttpClient<ICommunityDragonQueueService, CommunityDragonQueueService>();
            services.AddHttpClient<ICommunityDragonChampionService, CommunityDragonChampionService>();
            services.AddHttpClient<ICommunityDragonChallengeService, CommunityDragonChallengeService>();
            services.AddHttpClient<ICommunityDragonSkinService, CommunityDragonSkinService>();
            services.AddHttpClient<IDataDragonService, DataDragonService>();
            services.AddHttpClient<IOpggBuildService, OpggBuildService>();
            services.AddHttpClient<IOpggSummonerService, OpggSummonerService>();
            services.AddHttpClient<IRiotUniverseService, RiotUniverseService>();

            // HenrikDev clients also carry the rate limit handler: every call has to go through it,
            // and its state is shared because the quota belongs to the key.
            services.AddSingleton(_ => new HenrikDevRateLimitState());
            services.AddTransient<HenrikDevRateLimitHandler>();
            services.AddHttpClient<IValorantAccountService, ValorantAccountService>().AddHttpMessageHandler<HenrikDevRateLimitHandler>();
            services.AddHttpClient<IValorantMmrService, ValorantMmrService>().AddHttpMessageHandler<HenrikDevRateLimitHandler>();
            services.AddHttpClient<IValorantMatchService, ValorantMatchService>().AddHttpMessageHandler<HenrikDevRateLimitHandler>();
            services.AddHttpClient<IValorantStoredDataService, ValorantStoredDataService>().AddHttpMessageHandler<HenrikDevRateLimitHandler>();
            services.AddHttpClient<IValorantPlayerExtrasService, ValorantPlayerExtrasService>().AddHttpMessageHandler<HenrikDevRateLimitHandler>();
            services.AddHttpClient<IValorantMapService, ValorantMapService>();

            // The provider is picked at startup rather than at compile time: switching to the self-hosted box,
            // or falling back off it, is an environment variable and a restart rather than a deployment.
            // Groq by default: the Gemini free tier (20 requests a day) cannot carry the coach. An unknown value stops
            // the start rather than falling back silently on another provider.
            var setting = Environment.GetEnvironmentVariable("LLM_PROVIDER");
            var provider = string.IsNullOrWhiteSpace(setting) ? "groq" : setting.Trim().ToLowerInvariant();

            // Dedicated client: a generation runs far longer than the 100 second default of the typed
            // clients above, which would abort every request well before the model is done. A model running
            // on CPU needs far more room still, and its first call also pays to load the weights off disk.
            var defaultTimeout = provider == "ollama" ? 900 : 180;
            var llmTimeout = TimeSpan.FromSeconds(
                int.TryParse(Environment.GetEnvironmentVariable("LLM_TIMEOUT_SECONDS"), out var timeout) ? timeout : defaultTimeout);

            switch (provider)
            {
                case "ollama":
                    services.AddHttpClient(OllamaLlmService.HttpClientName, client => client.Timeout = llmTimeout);
                    services.AddScoped<ILlmService, OllamaLlmService>();
                    break;

                case "groq":
                    services.AddHttpClient(GroqLlmService.HttpClientName, client => client.Timeout = llmTimeout);
                    services.AddScoped<ILlmService, GroqLlmService>();
                    break;

                case "gemini":
                    services.AddHttpClient(GeminiLlmService.HttpClientName, client => client.Timeout = llmTimeout);
                    services.AddScoped<ILlmService, GeminiLlmService>();
                    break;

                default:
                    throw new InvalidOperationException($"LLM_PROVIDER \"{setting}\" is not one of gemini, groq, ollama.");
            }

            // Adding connection to the S3-compatible storage (Garage, formerly MinIO), through the MinIO client.
            // Garage rejects any region other than its own s3_region ("garage" by default), so S3_REGION must
            // match it; left empty, the client keeps its former behaviour (region resolved by the server).
            var s3Region = Environment.GetEnvironmentVariable("S3_REGION");
            services.AddMinio(client =>
            {
                client.WithEndpoint(Environment.GetEnvironmentVariable("S3_ENDPOINT") ?? throw new NotImplementedException())
                    .WithCredentials(
                        Environment.GetEnvironmentVariable("S3_ACCESS_KEY") ?? throw new NotImplementedException(),
                        Environment.GetEnvironmentVariable("S3_SECRET_KEY") ?? throw new NotImplementedException())
                    .WithSSL(false);

                if (!string.IsNullOrWhiteSpace(s3Region))
                {
                    client.WithRegion(s3Region);
                }

                client.Build();
            });
            services.AddScoped<INetworkStorageService, MinIOService>();

            return services;
        }
    }
}
