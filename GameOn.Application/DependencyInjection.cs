// <copyright file="DependencyInjection.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application
{
    using System.Reflection;
    using GameOn.Application.LeagueOfLegends.Coach.Services;
    using GameOn.Application.LeagueOfLegends.Live.Services;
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
            services.AddHostedService<RefreshLeagueSummonerRanksJob>();
            services.AddHostedService<RefreshLeagueQueuesJob>();
            services.AddHostedService<ProcessLoLCoachQueueJob>();
            services.AddHostedService<RefreshValorantPlayerRanksJob>();
            services.AddSingleton<IValorantBackgroundQueue, ValorantBackgroundQueue>();
            services.AddHostedService<ProcessValorantBackgroundQueueJob>();
            services.AddHostedService<RefreshValorantPlayerExtrasJob>();

            // PokeLoL runs are documents changed under a per-run lock, which only holds within one instance.
            services.AddSingleton<IPokelolRunLock, PokelolRunLock>();
            services.AddScoped<IPokelolBaseKitProvider, PokelolBaseKitProvider>();
            services.AddScoped<IPokelolTraitProvider, PokelolTraitProvider>();
            services.AddScoped<IPokelolRunService, PokelolRunService>();
            services.AddHostedService<SyncPokelolRunsJob>();
            return services;
        }
    }
}
