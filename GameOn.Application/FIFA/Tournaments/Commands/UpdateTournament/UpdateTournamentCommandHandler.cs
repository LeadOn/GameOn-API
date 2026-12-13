// <copyright file="UpdateTournamentCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.FIFA.Tournaments.Commands.UpdateTournament
{
    using GameOn.Application.Common.Services;
    using GameOn.Common.DTOs.Common;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// UpdateTournamentCommandHandler class.
    /// </summary>
    public class UpdateTournamentCommandHandler : IRequestHandler<UpdateTournamentCommand, InputResult<Tournament>>
    {
        private readonly IApplicationDbContext context;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="UpdateTournamentCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="mediator">Mediator, injected.</param>
        public UpdateTournamentCommandHandler(IApplicationDbContext context, ISender mediator)
        {
            this.context = context;
            this.mediator = mediator;
        }

        /// <inheritdoc />
        public async Task<InputResult<Tournament>> Handle(UpdateTournamentCommand request, CancellationToken cancellationToken)
        {
            var problem = TextBounds.Problem(
                new TextField("name", request.TournamentDto.Name, Tournament.NameMaxLength, Required: true),
                new TextField("description", request.TournamentDto.Description, Tournament.TextMaxLength),
                new TextField("logoUrl", request.TournamentDto.LogoUrl, Tournament.UrlMaxLength),
                new TextField("phase2ChallongeUrl", request.TournamentDto.Phase2ChallongeUrl, Tournament.UrlMaxLength),
                new TextField("rules", request.TournamentDto.Rules, Tournament.TextMaxLength));

            if (problem is not null)
            {
                return InputResult<Tournament>.Refused(problem);
            }

            var tournamentInDb = await this.context.Tournaments.FirstOrDefaultAsync(x => x.Id == request.TournamentId, cancellationToken);

            if (tournamentInDb is null)
            {
                throw new NotImplementedException();
            }

            tournamentInDb.Name = request.TournamentDto.Name;
            tournamentInDb.Description = request.TournamentDto.Description;
            tournamentInDb.PlannedFrom = request.TournamentDto.PlannedFrom;
            tournamentInDb.PlannedTo = request.TournamentDto.PlannedTo;
            tournamentInDb.LogoUrl = request.TournamentDto.LogoUrl;
            tournamentInDb.State = request.TournamentDto.State;
            tournamentInDb.Phase2ChallongeUrl = request.TournamentDto.Phase2ChallongeUrl;
            tournamentInDb.WinnerId = request.TournamentDto.WinnerId;
            tournamentInDb.WinPoints = request.TournamentDto.WinPoints;
            tournamentInDb.DrawPoints = request.TournamentDto.DrawPoints;
            tournamentInDb.LoosePoints = request.TournamentDto.LoosePoints;
            tournamentInDb.Rules = request.TournamentDto.Rules;
            tournamentInDb.Featured = request.TournamentDto.Featured;
            tournamentInDb.PhaseOneDoubleRound = request.TournamentDto.PhaseOneDoubleRound;

            this.context.Tournaments.Update(tournamentInDb);
            await this.context.SaveChangesAsync(cancellationToken);
            return InputResult<Tournament>.Accepted(tournamentInDb);
        }
    }
}
