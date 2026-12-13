// <copyright file="UpdatePlayerCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Players.Commands.UpdatePlayer
{
    using GameOn.Application.Common.Services;
    using GameOn.Common.DTOs.Common;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// UpdatePlayerCommandHandler class.
    /// </summary>
    public class UpdatePlayerCommandHandler : IRequestHandler<UpdatePlayerCommand, InputResult<Player>>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="UpdatePlayerCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public UpdatePlayerCommandHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc />
        public async Task<InputResult<Player>> Handle(UpdatePlayerCommand request, CancellationToken cancellationToken)
        {
            var problem = TextBounds.Problem(
                new TextField("fullName", request.Player.FullName, Player.FullNameMaxLength),
                new TextField("nickname", request.Player.Nickname, Player.NicknameMaxLength, Required: true),
                new TextField("keycloakId", request.Player.KeycloakId, Player.KeycloakIdMaxLength));

            if (problem is not null)
            {
                return InputResult<Player>.Refused(problem);
            }

            var playerInDb = await this.context.Players.FirstOrDefaultAsync(x => x.Id == request.Player.Id, cancellationToken);

            if (playerInDb == null)
            {
                throw new NotImplementedException();
            }

            playerInDb.FullName = request.Player.FullName;
            playerInDb.Nickname = request.Player.Nickname;
            playerInDb.KeycloakId = request.Player.KeycloakId;
            playerInDb.Archived = request.Player.Archived;

            this.context.Players.Update(playerInDb);
            await this.context.SaveChangesAsync(cancellationToken);
            return InputResult<Player>.Accepted(playerInDb);
        }
    }
}
