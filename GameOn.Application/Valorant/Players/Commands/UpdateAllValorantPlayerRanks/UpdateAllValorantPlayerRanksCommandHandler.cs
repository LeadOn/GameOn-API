// <copyright file="UpdateAllValorantPlayerRanksCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Valorant.Players.Commands.UpdateAllValorantPlayerRanks
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.Application.Common.Players;
    using GameOn.Application.Common.Players.Services;
    using GameOn.Application.Valorant.Players.Commands.UpdateValorantPlayer;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// UpdateAllValorantPlayerRanksCommandHandler class.
    /// </summary>
    public class UpdateAllValorantPlayerRanksCommandHandler : IRequestHandler<UpdateAllValorantPlayerRanksCommand>
    {
        private readonly IApplicationDbContext context;
        private readonly IServiceScopeFactory scopes;
        private readonly ILogger<UpdateAllValorantPlayerRanksCommandHandler> logger;
        private readonly IRefreshThrottle refreshThrottle;

        /// <summary>
        /// Initializes a new instance of the <see cref="UpdateAllValorantPlayerRanksCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="scopes">Scope factory, injected: one scope per account refreshed.</param>
        /// <param name="logger">Logger, injected.</param>
        /// <param name="refreshThrottle">Refresh delays of visitors, injected.</param>
        public UpdateAllValorantPlayerRanksCommandHandler(IApplicationDbContext context, IServiceScopeFactory scopes, ILogger<UpdateAllValorantPlayerRanksCommandHandler> logger, IRefreshThrottle refreshThrottle)
        {
            this.context = context;
            this.scopes = scopes;
            this.logger = logger;
            this.refreshThrottle = refreshThrottle;
        }

        /// <inheritdoc />
        public async Task Handle(UpdateAllValorantPlayerRanksCommand request, CancellationToken cancellationToken)
        {
            // Several HenrikDev calls per crew account, out of the 30 a minute the jobs share: a visitor's click
            // within the delay leaves the stored ranks.
            if (request.ApplyCooldown && !this.refreshThrottle.TryClaim(RefreshThrottle.ValorantCrew, RefreshThrottle.CrewCooldown, DateTime.UtcNow))
            {
                return;
            }

            var playerIds = await this.context.Players
                .InCrewOnly()
                .Where(x => !x.Archived
                    && (x.ValorantPuuid != null || (x.RiotGamesNickname != null && x.RiotGamesTagLine != null)))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

            foreach (var playerId in playerIds)
            {
                // One account failing (HenrikDev down, an unknown Riot ID answered with a 5xx...) must not
                // cost every account after it its refresh: this is a batch, not a single request, so the
                // failure is logged and the round moves on. The HenrikDev quota itself is handled upstream,
                // by the rate limit handler, which holds requests back instead of letting them fail. Each
                // account gets its own scope, so its own DbContext: a failure half-way leaves tracked changes
                // that the next account's SaveChanges would otherwise try to write again.
                try
                {
                    using var scope = this.scopes.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<ISender>();
                    await mediator.Send(new UpdateValorantPlayerCommand { Player = new Player { Id = playerId } }, cancellationToken);
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    this.logger.LogError(ex, "Valorant refresh failed for player {PlayerId}, moving on to the next one.", playerId);
                }

                // Spreads a full crew refresh over time rather than draining the shared quota in one burst,
                // which would leave a player's manual refresh waiting for the window to reset.
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
        }
    }
}