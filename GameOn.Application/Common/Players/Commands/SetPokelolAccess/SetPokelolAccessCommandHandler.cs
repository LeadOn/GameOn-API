// <copyright file="SetPokelolAccessCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Players.Commands.SetPokelolAccess
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// SetPokelolAccessCommandHandler class.
    /// </summary>
    public class SetPokelolAccessCommandHandler : IRequestHandler<SetPokelolAccessCommand, Player?>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="SetPokelolAccessCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public SetPokelolAccessCommandHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc />
        public async Task<Player?> Handle(SetPokelolAccessCommand request, CancellationToken cancellationToken)
        {
            var playerInDb = await this.context.Players.FirstOrDefaultAsync(x => x.Id == request.PlayerId, cancellationToken);

            if (playerInDb is null)
            {
                return null;
            }

            PokelolAccess.Set(playerInDb, request.Allowed, DateTime.UtcNow);
            await this.context.SaveChangesAsync(cancellationToken);

            return playerInDb;
        }
    }
}
