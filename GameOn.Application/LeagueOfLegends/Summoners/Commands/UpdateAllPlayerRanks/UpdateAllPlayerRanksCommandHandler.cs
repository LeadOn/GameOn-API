// <copyright file="UpdateAllPlayerRanksCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Commands.UpdateAllPlayerRanks
{
    using GameOn.Application.Common.Players;
    using GameOn.Application.Common.Players.Services;
    using GameOn.Application.LeagueOfLegends.Summoners.Commands.UpdatePlayerSummoner;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// UpdateAllPlayerRanksCommandHandler class.
    /// </summary>
    public class UpdateAllPlayerRanksCommandHandler : IRequestHandler<UpdateAllPlayerRanksCommand>
    {
        private readonly IApplicationDbContext context;
        private readonly IServiceScopeFactory scopes;
        private readonly IRefreshThrottle refreshThrottle;
        private readonly ILogger<UpdateAllPlayerRanksCommandHandler> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="UpdateAllPlayerRanksCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="scopes">Scope factory, injected: one scope per account refreshed.</param>
        /// <param name="refreshThrottle">Refresh delays of visitors, injected.</param>
        /// <param name="logger">Logger, injected.</param>
        public UpdateAllPlayerRanksCommandHandler(IApplicationDbContext context, IServiceScopeFactory scopes, IRefreshThrottle refreshThrottle, ILogger<UpdateAllPlayerRanksCommandHandler> logger)
        {
            this.context = context;
            this.scopes = scopes;
            this.refreshThrottle = refreshThrottle;
            this.logger = logger;
        }

        /// <inheritdoc />
        public async Task Handle(UpdateAllPlayerRanksCommand request, CancellationToken cancellationToken)
        {
            // About two Riot calls per crew account: a visitor's click within the delay leaves the stored ranks.
            if (request.ApplyCooldown && !this.refreshThrottle.TryClaim(RefreshThrottle.LoLCrew, RefreshThrottle.CrewCooldown, DateTime.UtcNow))
            {
                return;
            }

            // Crew accounts only: this is the automatic refresh, and an account outside the crew is one
            // we deliberately stopped tracking. It stays refreshable on demand through
            // PATCH lol/Summoner/{id}, which goes straight to UpdatePlayerSummonerCommand.
            var playerIds = await this.context.Players
                .InCrewOnly()
                .Where(x => x.RiotGamesPUUID != null && x.RiotGamesPUUID != string.Empty)
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

            foreach (var playerId in playerIds)
            {
                // One account failing (a PUUID Riot cannot decrypt, a timeout, a 5xx) must not cost every account
                // after it its refresh: a permanent failure falls at the same place on every tick. Each account gets
                // its own scope, so its own DbContext: a failure half-way leaves tracked changes that the next
                // account's SaveChanges would otherwise try to write again.
                try
                {
                    using var scope = this.scopes.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<ISender>();
                    await mediator.Send(new UpdatePlayerSummonerCommand { Player = new Player { Id = playerId } }, cancellationToken);
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    this.logger.LogError(ex, "LoL refresh failed for player {PlayerId}, moving on to the next one.", playerId);
                }
            }
        }
    }
}
