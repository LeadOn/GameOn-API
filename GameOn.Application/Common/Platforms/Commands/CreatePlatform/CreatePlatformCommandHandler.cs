// <copyright file="CreatePlatformCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Common.Platforms.Commands.CreatePlatform
{
    using GameOn.Application.Common.Services;
    using GameOn.Common.DTOs.Common;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;

    /// <summary>
    /// CreatePlatformCommandHandler class.
    /// </summary>
    public class CreatePlatformCommandHandler : IRequestHandler<CreatePlatformCommand, InputResult<Platform>>
    {
        private readonly IApplicationDbContext context;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="CreatePlatformCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="mediator">Mediator, injected.</param>
        public CreatePlatformCommandHandler(IApplicationDbContext context, ISender mediator)
        {
            this.context = context;
            this.mediator = mediator;
        }

        /// <inheritdoc />
        public async Task<InputResult<Platform>> Handle(CreatePlatformCommand request, CancellationToken cancellationToken)
        {
            var problem = TextBounds.Problem(
                new TextField("name", request.Name, Platform.NameMaxLength, Required: true));

            if (problem is not null)
            {
                return InputResult<Platform>.Refused(problem);
            }

            var platform = new Platform
            {
                Name = request.Name,
            };

            this.context.Platforms.Add(platform);
            await this.context.SaveChangesAsync(cancellationToken);
            return InputResult<Platform>.Accepted(platform);
        }
    }
}
