// <copyright file="GetPokelolAccessQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolAccess
{
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetPokelolAccessQueryHandler class.
    /// </summary>
    public class GetPokelolAccessQueryHandler : IRequestHandler<GetPokelolAccessQuery, bool>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolAccessQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        public GetPokelolAccessQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc/>
        public async Task<bool> Handle(GetPokelolAccessQuery request, CancellationToken cancellationToken)
        {
            // Asked on every PokeLoL request: the one column, and nobody is created here.
            var keycloakId = request.ConnectedPlayer.KeycloakId;
            return !string.IsNullOrEmpty(keycloakId)
                && await this.context.Players.AnyAsync(x => x.KeycloakId == keycloakId && x.PokelolAccess, cancellationToken);
        }
    }
}
