// <copyright file="RankedController.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Controllers.LeagueOfLegends
{
    using GameOn.Application.LeagueOfLegends.Ranked.Commands.UpdateRankedSeason;
    using GameOn.Application.LeagueOfLegends.Ranked.Queries.GetApexCutoffs;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using MediatR;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Swashbuckle.AspNetCore.Annotations;

    /// <summary>
    /// Ranked Controller: what the ranked ladder takes, and the ranks by season.
    /// </summary>
    [ApiController]
    [Route("lol/[controller]")]
    public class RankedController : ControllerBase
    {
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="RankedController"/> class.
        /// </summary>
        /// <param name="mediator">MediatR interface, injected.</param>
        public RankedController(ISender mediator)
        {
            this.mediator = mediator;
        }

        /// <summary>
        /// Get what Grandmaster and Challenger take in a queue: how many players each holds and the fewest LP among
        /// them, as league-v4 last said (read every six hours).
        /// </summary>
        /// <param name="queue">RANKED_SOLO_5x5 (default) or RANKED_FLEX_SR.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>200 OK with the tiers, 204 before the first reading.</returns>
        [HttpGet]
        [Route("apex")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Get what Grandmaster and Challenger take in a queue.")]
        [SwaggerResponse(200, "The apex tiers of the latest day read.", typeof(LoLApexDto))]
        [SwaggerResponse(204, "Never read.")]
        [SwaggerResponse(400, "Unknown ranked queue.")]
        public async Task<IActionResult> GetApex(string? queue, CancellationToken cancellationToken)
        {
            var queueType = string.IsNullOrWhiteSpace(queue) ? LoLRankOrder.SoloQueue : queue;
            if (!LoLRankOrder.RankedQueues.Contains(queueType))
            {
                return this.BadRequest("Unknown ranked queue.");
            }

            var apex = await this.mediator.Send(new GetApexCutoffsQuery { QueueType = queueType }, cancellationToken);
            return apex is null ? this.NoContent() : this.Ok(apex);
        }

        /// <summary>
        /// Write an account's rank over one season by hand (its end, its peak). The row is then the admin's: no
        /// reading of the League client replaces it. Both sides empty removes the row.
        /// </summary>
        /// <param name="update">The correction.</param>
        /// <returns>200 OK with the account's seasons.</returns>
        [HttpPut]
        [Authorize(Roles = "gameon_admin")]
        [Route("seasons")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Correct an account's rank over one season.")]
        [SwaggerResponse(200, "Written; the account's seasons.", typeof(LoLRankedSeasonsDto))]
        [SwaggerResponse(400, "Unknown queue, tier or division, or impossible LP.")]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(403, "Not an admin.")]
        [SwaggerResponse(404, "Unknown account or season.")]
        public async Task<IActionResult> UpdateSeason([FromBody] LoLRankedSeasonUpdateDto update)
        {
            var result = await this.mediator.Send(new UpdateRankedSeasonCommand { Update = update });
            return result.Status switch
            {
                UpdateRankedSeasonStatus.Updated => this.Ok(result.Seasons),
                UpdateRankedSeasonStatus.NotFound => this.NotFound(result.Message),
                _ => this.BadRequest(result.Message),
            };
        }
    }
}
