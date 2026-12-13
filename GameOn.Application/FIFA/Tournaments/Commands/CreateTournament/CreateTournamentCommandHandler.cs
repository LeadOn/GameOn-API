// <copyright file="CreateTournamentCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.FIFA.Tournaments.Commands.CreateTournament
{
    using GameOn.Application.Common.Services;
    using GameOn.Common.DTOs.Common;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;

    /// <summary>
    /// CreateTournamentCommandHandler class.
    /// </summary>
    public class CreateTournamentCommandHandler : IRequestHandler<CreateTournamentCommand, InputResult<Tournament>>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="CreateTournamentCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public CreateTournamentCommandHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc />
        public async Task<InputResult<Tournament>> Handle(CreateTournamentCommand request, CancellationToken cancellationToken)
        {
            var problem = TextBounds.Problem(
                new TextField("name", request.Tournament.Name, Tournament.NameMaxLength, Required: true),
                new TextField("description", request.Tournament.Description, Tournament.TextMaxLength),
                new TextField("logoUrl", request.Tournament.LogoUrl, Tournament.UrlMaxLength),
                new TextField("phase2ChallongeUrl", request.Tournament.Phase2ChallongeUrl, Tournament.UrlMaxLength),
                new TextField("rules", request.Tournament.Rules, Tournament.TextMaxLength));

            if (problem is not null)
            {
                return InputResult<Tournament>.Refused(problem);
            }

            this.context.Tournaments.Add(request.Tournament);
            await this.context.SaveChangesAsync(cancellationToken);
            return InputResult<Tournament>.Accepted(request.Tournament);
        }
    }
}
