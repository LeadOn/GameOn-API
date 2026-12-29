// <copyright file="RankedController.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Controllers.LeagueOfLegends
{
    using GameOn.Application.LeagueOfLegends.Ranked.Commands.ImportOpggSeasons;
    using GameOn.Application.LeagueOfLegends.Ranked.Commands.UpdateRankedSeason;
    using GameOn.Application.LeagueOfLegends.Ranked.Commands.UpsertLoLSeason;
    using GameOn.Application.LeagueOfLegends.Ranked.Queries.GetApexCutoffs;
    using GameOn.Application.LeagueOfLegends.Ranked.Queries.GetLoLSeasonCatalog;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Domain;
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

        /// <summary>
        /// List every League of Legends season and split in the catalogue, newest first, with its UTC boundaries and
        /// the ranked season (<c>rankedSeason</c>) grouping splits between two rank resets.
        /// </summary>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>200 OK with the season catalogue.</returns>
        [HttpGet]
        [Route("seasons/catalog")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "List every League of Legends season and split in the catalogue.")]
        [SwaggerResponse(200, "The season catalogue, newest first.", typeof(List<LoLSeason>))]
        public async Task<IActionResult> GetSeasonCatalog(CancellationToken cancellationToken)
        {
            return this.Ok(await this.mediator.Send(new GetLoLSeasonCatalogQuery(), cancellationToken));
        }

        /// <summary>
        /// Create or update a season/split in the <c>LoLSeason</c> catalogue (dates, year, split, or ranked season
        /// grouping), and re-link affected rank history snapshots.
        /// </summary>
        /// <param name="id">Riot's season ID.</param>
        /// <param name="season">The season values.</param>
        /// <returns>200 OK with the saved season.</returns>
        [HttpPut]
        [Authorize(Roles = "gameon_admin")]
        [Route("seasons/catalog/{id:int}")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Create or update a season/split in the LoLSeason catalogue.")]
        [SwaggerResponse(200, "Saved season.", typeof(LoLSeason))]
        [SwaggerResponse(400, "Invalid season ID, dates or ranked season name.")]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(403, "Not an admin.")]
        public async Task<IActionResult> UpsertSeasonCatalog(int id, [FromBody] LoLSeasonUpsertDto season)
        {
            var result = await this.mediator.Send(new UpsertLoLSeasonCommand { SeasonId = id, Season = season });
            return result.Status switch
            {
                UpsertLoLSeasonStatus.Saved => this.Ok(result.Season),
                _ => this.BadRequest(result.Message),
            };
        }

        /// <summary>
        /// Import historical season ranks, peaks, W/L records and main champion from OP.GG for accounts where
        /// JungleDiff has no data, and backfill missing <c>SeasonId</c> values on stored rank history snapshots.
        /// Never overwrites admin edits or League client readings.
        /// </summary>
        /// <param name="playerId">Optional account ID. When omitted, scans every non-archived crew account with a Riot ID.</param>
        /// <param name="includeOutOfCrew">When <paramref name="playerId"/> is omitted, also include accounts outside the crew.</param>
        /// <param name="overwriteSnapshots">When true, also lets OP.GG write End ranks on splits where JungleDiff already recorded snapshots (still never overwrites admin or client values).</param>
        /// <param name="backfillRankHistorySeasons">Also fill null <c>SeasonId</c> values on <c>LeagueOfLegendsRankHistory</c>. Defaults to true.</param>
        /// <returns>200 OK with the per-player import summary.</returns>
        [HttpPost]
        [Authorize(Roles = "gameon_admin")]
        [Route("seasons/import-opgg")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Import missing historical League of Legends season ranks and extras from OP.GG.")]
        [SwaggerResponse(200, "Import summary.", typeof(ImportLoLOpggSeasonsResultDto))]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(403, "Not an admin.")]
        public async Task<IActionResult> ImportOpggSeasons(
            int? playerId = null,
            bool includeOutOfCrew = false,
            bool overwriteSnapshots = false,
            bool backfillRankHistorySeasons = true)
        {
            return this.Ok(await this.mediator.Send(new ImportOpggSeasonsCommand
            {
                PlayerId = playerId,
                IncludeOutOfCrew = includeOutOfCrew,
                OverwriteSnapshots = overwriteSnapshots,
                BackfillRankHistorySeasons = backfillRankHistorySeasons,
            }));
        }
    }
}
