// <copyright file="PokelolOpenAttribute.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Classes
{
    using GameOn.Application.Common.Players.Services;
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolAccess;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using MediatR;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Mvc.Filters;

    /// <summary>
    /// Answers 404 on every PokeLoL route while it is closed (<see cref="PokelolOpening"/>, coded
    /// <see cref="PokelolErrorCodes.Closed"/>), and to every caller an admin has not allowed once it is open
    /// (<see cref="PokelolAccess"/>, coded <see cref="PokelolErrorCodes.NoAccess"/>), but on the routes marked
    /// <see cref="PokelolAlwaysOpenAttribute"/>. A 404 because the fronts already read it as "this API has no PokeLoL" and
    /// draw nothing.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class PokelolOpenAttribute : Attribute, IAsyncResourceFilter
    {
        /// <inheritdoc/>
        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            var route = context.ActionDescriptor.EndpointMetadata;
            if (!route.OfType<PokelolAlwaysOpenAttribute>().Any())
            {
                var user = context.HttpContext.User;
                var isOpen = PokelolOpening.IsOpen(PokelolOpening.OpenSince(), DateTime.UtcNow);
                var isAdminPass = route.OfType<PokelolAdminPassAttribute>().Any() && user.IsInRole(PlayerIdentityJson.AdminRole);
                var isAllowed = isOpen && !isAdminPass && user.Identity?.IsAuthenticated == true
                    && await context.HttpContext.RequestServices.GetRequiredService<ISender>()
                        .Send(new GetPokelolAccessQuery { ConnectedPlayer = user.GetConnectedPlayer() }, context.HttpContext.RequestAborted);

                if (PokelolAccess.Refusal(isOpen, isAllowed, isAdminPass) is { } code)
                {
                    var message = code == PokelolErrorCodes.Closed ? "PokeLoL est désactivé pour le moment." : "PokeLoL est réservé aux joueurs qui y ont accès : demande à un admin.";
                    context.Result = new ObjectResult(new { message, code }) { StatusCode = StatusCodes.Status404NotFound };
                    return;
                }
            }

            await next();
        }
    }
}
