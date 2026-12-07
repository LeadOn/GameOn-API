// <copyright file="NuzlolErrorsAttribute.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Classes
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Mvc.Filters;

    /// <summary>
    /// Answers a NuzLoL refusal with its status and its French message, as { message }. The API has no global
    /// exception middleware, so without this a refused action would reach the player as a bare 500.
    /// </summary>
    public sealed class NuzlolErrorsAttribute : ExceptionFilterAttribute
    {
        /// <inheritdoc/>
        public override void OnException(ExceptionContext context)
        {
            if (context.Exception is NuzlolEngineException refused)
            {
                context.Result = new ObjectResult(new { message = refused.Message }) { StatusCode = refused.StatusCode };
                context.ExceptionHandled = true;
            }
        }
    }
}
