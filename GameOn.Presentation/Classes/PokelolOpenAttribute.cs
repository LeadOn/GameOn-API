// <copyright file="PokelolOpenAttribute.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Classes
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Mvc.Filters;

    /// <summary>
    /// Answers 404 coded <see cref="PokelolErrorCodes.Closed"/> on every route while PokeLoL is closed
    /// (<see cref="PokelolOpening"/>), but those marked <see cref="PokelolAlwaysOpenAttribute"/>. A 404 because the fronts
    /// already read it as "this API has no PokeLoL" and draw nothing.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class PokelolOpenAttribute : Attribute, IResourceFilter
    {
        /// <inheritdoc/>
        public void OnResourceExecuting(ResourceExecutingContext context)
        {
            if (PokelolOpening.IsOpen(PokelolOpening.OpenSince(), DateTime.UtcNow)
                || context.ActionDescriptor.EndpointMetadata.OfType<PokelolAlwaysOpenAttribute>().Any())
            {
                return;
            }

            context.Result = new ObjectResult(new { message = "PokeLoL est désactivé pour le moment.", code = PokelolErrorCodes.Closed }) { StatusCode = StatusCodes.Status404NotFound };
        }

        /// <inheritdoc/>
        public void OnResourceExecuted(ResourceExecutedContext context)
        {
        }
    }
}
