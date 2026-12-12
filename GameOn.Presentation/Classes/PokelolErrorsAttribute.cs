// <copyright file="PokelolErrorsAttribute.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Classes
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.Mvc.Filters;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// Answers a PokeLoL refusal with its status and its French message, as { message }, and a run written by
    /// someone else meanwhile with a 409. The API has no global exception middleware, so without this a refused
    /// action would reach the player as a bare 500.
    /// </summary>
    public sealed class PokelolErrorsAttribute : ExceptionFilterAttribute
    {
        /// <inheritdoc/>
        public override void OnException(ExceptionContext context)
        {
            if (context.Exception is PokelolEngineException refused)
            {
                context.Result = new ObjectResult(new { message = refused.Message }) { StatusCode = refused.StatusCode };
                context.ExceptionHandled = true;
            }
            else if (context.Exception is DbUpdateConcurrencyException)
            {
                // The run was written by someone else between this request's read and its write (row version): nothing
                // was saved, the player only has to try again on the fresh run.
                context.Result = new ObjectResult(new { message = "La run a changé pendant l’opération (une game, une autre action) : rien n’a été enregistré, réessaie." }) { StatusCode = StatusCodes.Status409Conflict };
                context.ExceptionHandled = true;
            }
        }
    }
}
