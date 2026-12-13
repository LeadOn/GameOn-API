// <copyright file="UpdateValorantPlayerAdminCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Valorant.Players.Commands.UpdateValorantPlayerAdmin
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.Application.Common.Services;
    using GameOn.Application.Valorant.Players.Commands.UpdateValorantPlayer;
    using GameOn.Common.DTOs.Common;
    using GameOn.Common.DTOs.Valorant;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// UpdateValorantPlayerAdminCommandHandler class.
    /// </summary>
    public class UpdateValorantPlayerAdminCommandHandler : IRequestHandler<UpdateValorantPlayerAdminCommand, UpdateValorantPlayerAdminResultDto>
    {
        private readonly IApplicationDbContext context;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="UpdateValorantPlayerAdminCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="mediator">Mediator interface, injected.</param>
        public UpdateValorantPlayerAdminCommandHandler(
            IApplicationDbContext context,
            ISender mediator)
        {
            this.context = context;
            this.mediator = mediator;
        }

        /// <inheritdoc />
        public async Task<UpdateValorantPlayerAdminResultDto> Handle(UpdateValorantPlayerAdminCommand request, CancellationToken cancellationToken)
        {
            // Stored as typed (no lookup happens before the save): refused when it does not fit.
            var problem = TextBounds.Problem(
                new TextField("riotGamesNickname", request.Player.RiotGamesNickname, Player.RiotGamesNicknameMaxLength),
                new TextField("riotGamesTagLine", request.Player.RiotGamesTagLine, Player.RiotGamesTagLineMaxLength));

            if (problem is not null)
            {
                return new UpdateValorantPlayerAdminResultDto { Status = RiotIdUpdateStatus.InvalidField, Problem = problem };
            }

            var playerInDb = request.Player.Id != 0
                ? await this.context.Players.FirstOrDefaultAsync(x => x.Id == request.Player.Id, cancellationToken)
                : await this.context.Players.FirstOrDefaultAsync(x => x.KeycloakId != null && x.KeycloakId == request.Player.KeycloakId, cancellationToken);

            if (playerInDb == null)
            {
                throw new NotImplementedException();
            }

            if (!string.IsNullOrWhiteSpace(request.Player.RiotGamesNickname) && !string.IsNullOrWhiteSpace(request.Player.RiotGamesTagLine))
            {
                var existingPlayer = await this.context.Players.FirstOrDefaultAsync(
                    x => x.RiotGamesNickname == request.Player.RiotGamesNickname && x.RiotGamesTagLine == request.Player.RiotGamesTagLine,
                    cancellationToken);

                if (existingPlayer is not null && existingPlayer.Id != playerInDb.Id)
                {
                    return new UpdateValorantPlayerAdminResultDto { Status = RiotIdUpdateStatus.RiotIdTaken };
                }

                playerInDb.RiotGamesNickname = request.Player.RiotGamesNickname;
                playerInDb.RiotGamesTagLine = request.Player.RiotGamesTagLine;
                playerInDb.ValorantPuuid = null;

                this.context.Players.Update(playerInDb);
                await this.context.SaveChangesAsync(cancellationToken);
            }

            return new UpdateValorantPlayerAdminResultDto
            {
                Status = RiotIdUpdateStatus.Updated,
                Player = await this.mediator.Send(new UpdateValorantPlayerCommand { Player = playerInDb }, cancellationToken),
            };
        }
    }
}