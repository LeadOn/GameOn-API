// <copyright file="CreateHighlightCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Highlights.Commands.CreateHighlight
{
    using GameOn.Application.Common.Players.Queries.GetPlayerById;
    using GameOn.Application.Common.Services;
    using GameOn.Application.FIFA.FifaGamePlayed.Queries.GetFifaGamePlayedById;
    using GameOn.Common.DTOs.Common;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;

    /// <summary>
    /// CreateHighlightCommandHandler class.
    /// </summary>
    public class CreateHighlightCommandHandler : IRequestHandler<CreateHighlightCommand, InputResult<Highlight>>
    {
        private readonly IApplicationDbContext context;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="CreateHighlightCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="mediator">Mediator, injected.</param>
        public CreateHighlightCommandHandler(IApplicationDbContext context, ISender mediator)
        {
            this.context = context;
            this.mediator = mediator;
        }

        /// <inheritdoc />
        public async Task<InputResult<Highlight>> Handle(CreateHighlightCommand request, CancellationToken cancellationToken)
        {
            var problem = TextBounds.Problem(
                new TextField("name", request.Highlight.Name, Highlight.NameMaxLength, Required: true),
                new TextField("description", request.Highlight.Description, Highlight.DescriptionMaxLength),
                new TextField("externalUrl", request.Highlight.ExternalUrl, Highlight.ExternalUrlMaxLength));

            if (problem is not null)
            {
                return InputResult<Highlight>.Refused(problem);
            }

            var playerInDb = await this.mediator.Send(
                new GetPlayerByIdQuery { PlayerId = request.Highlight.CreatedById },
                cancellationToken);

            if (playerInDb is null)
            {
                throw new NotImplementedException();
            }

            var gameInDb = await this.mediator.Send(new GetFifaGamePlayedByIdQuery { FifaGamePlayedId = request.Highlight.FifaGameId }, cancellationToken);

            if (gameInDb is null)
            {
                throw new NotImplementedException();
            }

            this.context.Highlights.Add(request.Highlight);
            await this.context.SaveChangesAsync(cancellationToken);
            return InputResult<Highlight>.Accepted(request.Highlight);
        }
    }
}
