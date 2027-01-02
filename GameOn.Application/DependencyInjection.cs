// <copyright file="DependencyInjection.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application
{
    using System.Reflection;
    using GameOn.Application.Common.Players.Services;
    using GameOn.Application.LeagueOfLegends.Coach.Services;
    using GameOn.Application.LeagueOfLegends.Live.Services;
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Application.Services.Jobs;
    using GameOn.Application.Valorant.Background.Services;
    using GameOn.Common.Exceptions;
    using GameOn.Common.Interfaces;
    using GameOn.External;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Dependency Injection class.
    /// </summary>
    public static class DependencyInjection
    {
        /// <summary>
        /// Adds all Application dependency injections.
        /// </summary>
        /// <param name="services">IServiceCollection object.</param>
        /// <returns>IServiceCollection.</returns>
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
                cfg.LicenseKey = Environment.GetEnvironmentVariable("MEDIATR_LICENSE_KEY") ?? throw new MissingEnvironmentVariableException("MEDIATR_LICENSE_KEY");
            });
            services.AddExternal();

            // The coach queue is the state, so there can only be one of it, and exactly one consumer works
            // through it - that single consumer is what keeps calls to the model inside the provider's
            // allowance.
            services.AddSingleton<ILoLCoachQueue, LoLCoachQueue>();

            // Spectator-v5 answers are shared by every request, which is the whole point: one Riot call per
            // account per minute at most, however many people have the home page open.
            services.AddSingleton<ILoLLiveGameCache, LoLLiveGameCache>();
            services.AddSingleton<IValorantBackgroundQueue, ValorantBackgroundQueue>();

            // Refreshes asked by visitors share one delay per account and per crew, held in memory.
            services.AddSingleton<IRefreshThrottle, RefreshThrottle>();

            services.AddScoped<ILoLMatchFetcher, LoLMatchFetcher>();

            // PokeLoL runs are documents changed under a per-run lock, which only holds within one instance.
            services.AddSingleton<IPokelolRunLock, PokelolRunLock>();
            services.AddScoped<IPokelolBaseKitProvider, PokelolBaseKitProvider>();
            services.AddScoped<IPokelolTraitProvider, PokelolTraitProvider>();
            services.AddScoped<IPokelolSkinValueProvider, PokelolSkinValueProvider>();
            services.AddScoped<IPokelolRunService, PokelolRunService>();
            services.AddScoped<IPokelolTradeService, PokelolTradeService>();

            // An instance started next to the deployed one (a developer's API on the production database)
            // must not run the jobs a second time: two PokeLoL syncs would race on the same runs, whose lock
            // only holds within one instance, and every Riot refresh would be paid twice. Its queues still
            // take requests (coach, Valorant), which then wait for a consumer that is not there.
            if (!BackgroundJobsDisabled())
            {
                services.AddHostedService<RefreshLeagueSummonerRanksJob>();
                services.AddHostedService<RefreshLeagueQueuesJob>();
                services.AddHostedService<ProcessLoLCoachQueueJob>();
                services.AddHostedService<RefreshValorantPlayerRanksJob>();
                services.AddHostedService<ProcessValorantBackgroundQueueJob>();
                services.AddHostedService<RefreshValorantPlayerExtrasJob>();
                services.AddHostedService<SyncPokelolRunsJob>();
                services.AddHostedService<RefreshLeaguePlayerExtrasJob>();
                services.AddHostedService<RefreshLoLApexCutoffsJob>();
            }

            return services;
        }

        /// <summary>
        /// True when <c>BACKGROUND_JOBS_DISABLED</c> is <c>true</c> or <c>1</c>: the instance serves requests
        /// only.
        /// </summary>
        /// <returns>Whether the background jobs stay off.</returns>
        private static bool BackgroundJobsDisabled()
        {
            var value = Environment.GetEnvironmentVariable("BACKGROUND_JOBS_DISABLED")?.Trim();
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) || value == "1";
        }
    }
}
