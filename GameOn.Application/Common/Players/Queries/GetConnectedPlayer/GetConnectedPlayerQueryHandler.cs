// <copyright file="GetConnectedPlayerQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Players.Queries.GetConnectedPlayer
{
    using GameOn.Application.Common.Players.Queries.GetPlayerById;
    using GameOn.Application.Common.Services;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetConnectedPlayerQueryHandler class.
    /// </summary>
    public class GetConnectedPlayerQueryHandler : IRequestHandler<GetConnectedPlayerQuery, Player?>
    {
        private readonly IApplicationDbContext context;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetConnectedPlayerQueryHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="mediator">MediatR, injected.</param>
        public GetConnectedPlayerQueryHandler(IApplicationDbContext context, ISender mediator)
        {
            this.context = context;
            this.mediator = mediator;
        }

        /// <inheritdoc />
        public async Task<Player?> Handle(GetConnectedPlayerQuery request, CancellationToken cancellationToken)
        {
            // A subject longer than the column could be neither stored nor found again: an unknown user.
            if (request.ConnectedPlayer.KeycloakId.Length > Player.KeycloakIdMaxLength)
            {
                return null;
            }

            var userInDb = await this.context.Players.FirstOrDefaultAsync(x => x.KeycloakId == request.ConnectedPlayer.KeycloakId, cancellationToken);

            if (userInDb is null)
            {
                var fullName = request.ConnectedPlayer.Email;

                if (request.ConnectedPlayer.FirstName is not null)
                {
                    fullName = request.ConnectedPlayer.FirstName;
                    if (request.ConnectedPlayer.LastName is not null)
                    {
                        fullName += " " + request.ConnectedPlayer.LastName;
                    }
                }

                var nickname = fullName;

                if (request.ConnectedPlayer.PreferredUsername is not null)
                {
                    nickname = request.ConnectedPlayer.PreferredUsername;
                }

                // Creating user. Names come from the token, which the player cannot correct here: cut to fit
                // (a 500 on this first insert would lock the account out of every route).
                var user = new Player
                {
                    KeycloakId = request.ConnectedPlayer.KeycloakId,
                    CreatedOn = DateTime.UtcNow,
                    FullName = TextBounds.Clip(fullName, Player.FullNameMaxLength),
                    Nickname = TextBounds.Clip(nickname, Player.NicknameMaxLength),
                };

                this.context.Players.Add(user);
                await this.context.SaveChangesAsync(cancellationToken);
                userInDb = await this.context.Players.FirstOrDefaultAsync(x => x.KeycloakId == request.ConnectedPlayer.KeycloakId, cancellationToken);
            }

#pragma warning disable CS8602 // Dereference of a possibly null reference.
            return await this.mediator.Send(new GetPlayerByIdQuery { PlayerId = userInDb.Id }, cancellationToken);
#pragma warning restore CS8602 // Dereference of a possibly null reference.
        }
    }
}
