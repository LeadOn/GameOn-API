// <copyright file="NuzlolOpenAttribute.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Classes
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Mvc.Filters;

    /// <summary>
    /// Answers 404 coded <see cref="NuzlolErrorCodes.Closed"/> on every route while NuzLoL is closed
    /// (<see cref="NuzlolOpening"/>), but those marked <see cref="NuzlolAlwaysOpenAttribute"/>. A 404 because the fronts
    /// already read it as "this API has no NuzLoL" and draw nothing.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class NuzlolOpenAttribute : Attribute, IResourceFilter
    {
        /// <inheritdoc/>
        public void OnResourceExecuting(ResourceExecutingContext context)
        {
            if (NuzlolOpening.IsOpen(NuzlolOpening.OpenSince(), DateTime.UtcNow)
                || context.ActionDescriptor.EndpointMetadata.OfType<NuzlolAlwaysOpenAttribute>().Any())
            {
                return;
            }

            context.Result = new ObjectResult(new { message = "PokeLoL est désactivé pour le moment.", code = NuzlolErrorCodes.Closed }) { StatusCode = StatusCodes.Status404NotFound };
        }

        /// <inheritdoc/>
        public void OnResourceExecuted(ResourceExecutedContext context)
        {
        }
    }
}
