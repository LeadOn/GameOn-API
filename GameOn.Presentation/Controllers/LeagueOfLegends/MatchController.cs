// <copyright file="MatchController.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Controllers.LeagueOfLegends
{
    using GameOn.Application.Common.Players.Queries.GetConnectedPlayer;
    using GameOn.Application.LeagueOfLegends.Matches.Commands.ImportCustomLoLGame;
    using GameOn.Application.LeagueOfLegends.Matches.Commands.ImportLoLGames;
    using GameOn.Application.LeagueOfLegends.Matches.Commands.RecomputeLoLGameRankChanges;
    using GameOn.Application.LeagueOfLegends.Matches.Commands.RecomputeLoLGameStats;
    using GameOn.Application.LeagueOfLegends.Matches.Commands.ReportLoLGameClientRank;
    using GameOn.Application.LeagueOfLegends.Matches.Commands.UpdateLoLGame;
    using GameOn.Application.LeagueOfLegends.Matches.Queries.GetGameById;
    using GameOn.Application.LeagueOfLegends.Matches.Queries.GetGameTimelineByMatchId;
    using GameOn.Application.LeagueOfLegends.Matches.Queries.GetLastGamesPlayed;
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Domain;
    using GameOn.Presentation.Classes;
    using MediatR;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Swashbuckle.AspNetCore.Annotations;

    /// <summary>
    /// Match Controller.
    /// </summary>
    [ApiController]
    [Route("lol/[controller]")]
    public class MatchController : ControllerBase
    {
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="MatchController"/> class.
        /// </summary>
        /// <param name="mediator">MediatR interface, injected.</param>
        public MatchController(ISender mediator)
        {
            this.mediator = mediator;
        }

        /// <summary>
        /// Get last matches played by Summoner.
        /// </summary>
        /// <param name="playerId">GameOn! Player ID.</param>
        /// <param name="page">Pagination current page.</param>
        /// <param name="size">Pagination size.</param>
        /// <param name="rankedOnly">Only get ranked only games.</param>
        /// <param name="queues">Filter games by queue IDs, comma-separated (Riot queueId, see LoLQueue).</param>
        /// <param name="startDate">Only get games starting on or after this date (inclusive).</param>
        /// <param name="endDate">Only get games starting on or before this date (inclusive).</param>
        /// <param name="teamPosition">Only get games where the player played this position (TOP, JUNGLE, MIDDLE, BOTTOM, UTILITY).</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>200 OK with Player's game list.</returns>
        [HttpGet]
        [Route("player/{playerId:int}")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Get last games played by summoner.")]
        [SwaggerResponse(200, "Games played.", typeof(List<LoLGame>))]
        [SwaggerResponse(400, "Unreadable queues filter.")]
        [SwaggerResponse(404, "Player not found / no Riot Games PUUID found.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> GetLastGamesForUser(int playerId, int? page, int? size, bool rankedOnly = false, string? queues = null, DateTime? startDate = null, DateTime? endDate = null, string? teamPosition = null, CancellationToken cancellationToken = default)
        {
            if (!LoLQueueIds.TryParse(queues, out var queueIds))
            {
                return this.BadRequest(LoLQueueIds.Problem);
            }

            var lastGames = await this.mediator.Send(new GetLastGamesPlayedQuery { PlayerId = playerId, Page = page ?? 1, NumberOfResults = size ?? 10, RankedGamesOnly = rankedOnly, QueueIds = queueIds, StartDate = startDate, EndDate = endDate, TeamPosition = teamPosition }, cancellationToken);

            if (lastGames is not null)
            {
                return this.Ok(lastGames);
            }
            else
            {
                return this.NotFound();
            }
        }

        /// <summary>
        /// Get last matches played.
        /// </summary>
        /// <param name="page">Pagination current page.</param>
        /// <param name="size">Pagination size.</param>
        /// <param name="rankedOnly">Only get ranked only games.</param>
        /// <param name="queues">Filter games by queue IDs, comma-separated (Riot queueId, see LoLQueue).</param>
        /// <param name="startDate">Only get games starting on or after this date (inclusive).</param>
        /// <param name="endDate">Only get games starting on or before this date (inclusive).</param>
        /// <param name="includeSmurfs">If false, a game played on a smurf account alone is left out of the shared history. Defaults to true. Decides whether a game is listed, not which participants it shows.</param>
        /// <param name="includeOutOfCrew">If true, a game played by tracked accounts outside the crew alone is listed too. Defaults to false: this list is the crew's history.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>200 OK with game list.</returns>
        [HttpGet]
        [Route("last")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Get last games played.")]
        [SwaggerResponse(200, "Games played.", typeof(List<LoLGame>))]
        [SwaggerResponse(400, "Unreadable queues filter.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> GetLastGamesPlayed(int? page, int? size, bool rankedOnly = false, string? queues = null, DateTime? startDate = null, DateTime? endDate = null, bool includeSmurfs = true, bool includeOutOfCrew = false, CancellationToken cancellationToken = default)
        {
            if (!LoLQueueIds.TryParse(queues, out var queueIds))
            {
                return this.BadRequest(LoLQueueIds.Problem);
            }

            var lastGames = await this.mediator.Send(new GetLastGamesPlayedQuery { Page = page ?? 1, NumberOfResults = size ?? 10, RankedGamesOnly = rankedOnly, QueueIds = queueIds, StartDate = startDate, EndDate = endDate, IncludeSmurfs = includeSmurfs, IncludeOutOfCrew = includeOutOfCrew }, cancellationToken);

            if (lastGames is not null)
            {
                return this.Ok(lastGames);
            }
            else
            {
                return this.NotFound();
            }
        }

        /// <summary>
        /// Get match by ID.
        /// </summary>
        /// <param name="matchId">Match ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>200 OK with Match.</returns>
        [HttpGet]
        [Route("{matchId}")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Get Match by ID.")]
        [SwaggerResponse(200, "Match.", typeof(LoLGame))]
        [SwaggerResponse(204, "Match not stored: no body (the fronts read it as \"missing\").")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> GetById(string matchId, CancellationToken cancellationToken)
        {
            // Ok(null) answers 204, kept on purpose: JungleDiff (desktop panel included) reads it as "not stored", and
            // a 404 would land in its error path. Switch to 404 only once the fronts accept it.
            return this.Ok(await this.mediator.Send(new GetGameByIdQuery { MatchId = matchId }, cancellationToken));
        }

        /// <summary>
        /// Get match timeline by ID.
        /// </summary>
        /// <param name="matchId">Match ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>200 OK with Match timeline.</returns>
        [HttpGet]
        [Route("{matchId}/timeline")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Get Match Timeline by ID.")]
        [SwaggerResponse(200, "Match Timeline.", typeof(List<LoLGameTimelineFrame>))]
        [SwaggerResponse(404, "Match not found")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> GetGameTimeline(string matchId, CancellationToken cancellationToken)
        {
            return this.Ok(await this.mediator.Send(new GetGameTimelineByMatchIdQuery { MatchId = matchId }, cancellationToken));
        }

        /// <summary>
        /// Update match by ID.
        /// </summary>
        /// <param name="matchId">Match ID.</param>
        /// <returns>200 OK with Match.</returns>
        [HttpPost]
        [Route("{matchId}/update")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Update Match information (retrieve data from Riot Games).")]
        [SwaggerResponse(204, "Success.")]
        [SwaggerResponse(404, "Match not stored.")]
        [SwaggerResponse(422, "Riot refuses this game for good (riot_refused).")]
        [SwaggerResponse(429, "Riot's quota is used up, retry later (riot_rate_limited).")]
        [SwaggerResponse(503, "Retry later (riot_key_unconfirmed, riot_not_available_yet, riot_unavailable).")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> UpdateMatch(string matchId)
        {
            return this.RiotImportResult(await this.mediator.Send(new UpdateLoLGameCommand { MatchId = matchId }));
        }

        /// <summary>
        /// Import a match by ID (retrieve data from Riot Games and store it in database).
        /// </summary>
        /// <param name="matchId">Match ID.</param>
        /// <param name="executeUpdate">If true, immediately retrieves the match's details from Riot Games after importing it.</param>
        /// <returns>204 No Content, or { message, code } when the game could not be read from Riot.</returns>
        /// <remarks>
        /// Nothing is stored when Riot does not serve the game. A 4xx other than 401 and 429 is final; the JungleDiff
        /// desktop app retries everything else.
        /// </remarks>
        [HttpPost]
        [Authorize]
        [Route("{matchId}/import")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Import a Match by ID (retrieve data from Riot Games).")]
        [SwaggerResponse(204, "Success.")]
        [SwaggerResponse(400, "Malformed match ID (expected PLATFORM_GAMEID, like EUW1_7412345678).")]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(404, "Connected player not found.")]
        [SwaggerResponse(422, "Riot refuses this game for good (riot_refused).")]
        [SwaggerResponse(429, "Riot's quota is used up, retry later (riot_rate_limited).")]
        [SwaggerResponse(500, "Unknown error happened.")]
        [SwaggerResponse(503, "Retry later (riot_key_unconfirmed, riot_not_available_yet, riot_unavailable).")]
        public async Task<IActionResult> ImportMatch(string matchId, bool executeUpdate = true)
        {
            if (!LoLMatchIdFormat.IsValid(matchId))
            {
                return this.BadRequest("Malformed match ID.");
            }

            var connectedPlayer = await this.mediator.Send(new GetConnectedPlayerQuery { ConnectedPlayer = this.User.GetConnectedPlayer() });

            if (connectedPlayer is null)
            {
                return this.NotFound();
            }

            return this.RiotImportResult(await this.mediator.Send(new ImportLoLGamesCommand { MatchIDs = new List<string> { matchId }, Player = connectedPlayer, ExecuteUpdate = executeUpdate }));
        }

        /// <summary>
        /// Import a custom game from a League client payload.
        /// </summary>
        /// <param name="command">The game (and, ideally, its timeline) as captured on the League client.</param>
        /// <returns>200 OK with a summary of what was imported.</returns>
        /// <remarks>
        /// Custom games are unreachable through the Riot Games API: they never show up in match-v5's
        /// match list, and fetching one by ID answers 404 or an empty Abort_Unexpected stub. The only
        /// source left is the League client's own match history, which scripts/fetch_custom_games_lcu.py
        /// dumps and posts here.
        /// </remarks>
        [HttpPost]
        [Authorize(Roles = "gameon_admin")]
        [Route("custom/import")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Import a custom game from a League client payload.")]
        [SwaggerResponse(200, "Imported game summary.", typeof(ImportCustomLoLGameResultDto))]
        [SwaggerResponse(400, "Invalid payload.")]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(403, "Not enough roles.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> ImportCustomMatch([FromBody] ImportCustomLoLGameCommand command)
        {
            command.ConnectedPlayer = null;
            return this.CustomImportResult(await this.mediator.Send(command));
        }

        /// <summary>
        /// Import a custom game the signed-in player played, sent by their own League client.
        /// </summary>
        /// <param name="command">The game and its timeline, as the League client serves them.</param>
        /// <returns>200 OK with a summary of what was imported, or of why the stored game was kept.</returns>
        /// <remarks>
        /// Sent by the JungleDiff desktop app at the end of every custom game. Only custom games (match-v5
        /// serves the others, with more data) and only games one of the player's accounts played. Every
        /// crew member in the lobby may send the same game: the first copy is kept, and a later one only
        /// replaces it when it brings the timeline the stored one lacks.
        /// </remarks>
        [HttpPost]
        [Authorize]
        [Route("custom/client")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Import a custom game the signed-in player played, from their League client.")]
        [SwaggerResponse(200, "Imported, or kept as stored.", typeof(ImportCustomLoLGameResultDto))]
        [SwaggerResponse(400, "Invalid payload.")]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(403, "None of the player's accounts played the game.")]
        [SwaggerResponse(404, "Connected player not found.")]
        [SwaggerResponse(409, "Not a custom game.")]
        public async Task<IActionResult> ImportCustomMatchFromClient([FromBody] ImportCustomLoLGameCommand command)
        {
            command.ConnectedPlayer = this.User.GetConnectedPlayer();
            return this.CustomImportResult(await this.mediator.Send(command));
        }

        /// <summary>
        /// Record the rank reading the player's League client took on each side of a ranked game.
        /// </summary>
        /// <param name="matchId">Match-v5 match ID (e.g. EUW1_7212345678).</param>
        /// <param name="report">The account and its two readings.</param>
        /// <returns>200 OK with what became of the reading.</returns>
        /// <remarks>
        /// Sent by the JungleDiff desktop app. Riot's public API has no per-game LP; the client does. The
        /// reading is kept apart from the computed rank change, so a match resync or a recompute never loses
        /// it, and it is only used when it agrees with the game's result.
        /// </remarks>
        [HttpPost]
        [Authorize]
        [Route("{matchId}/client-rank")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Record the rank reading a League client took around a ranked game.")]
        [SwaggerResponse(200, "Recorded.", typeof(LoLClientRankReportResultDto))]
        [SwaggerResponse(400, "Malformed match ID, queue or readings.")]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(403, "The PUUID is not one of the signed-in player's accounts.")]
        [SwaggerResponse(404, "Connected player not found.")]
        public async Task<IActionResult> ReportClientRank(string matchId, [FromBody] LoLClientRankReportRequestDto report)
        {
            var result = await this.mediator.Send(new ReportLoLGameClientRankCommand
            {
                ConnectedPlayer = this.User.GetConnectedPlayer(),
                MatchId = matchId,
                Report = report,
            });

            return result.Status switch
            {
                ReportLoLGameClientRankStatus.Recorded => this.Ok(result.Result),
                ReportLoLGameClientRankStatus.PlayerNotFound => this.NotFound(result.Message),
                ReportLoLGameClientRankStatus.NotYourAccount => this.StatusCode(403, result.Message),
                _ => this.BadRequest(result.Message),
            };
        }

        /// <summary>
        /// Recompute the LP won or lost in each ranked game from the stored rank snapshots.
        /// </summary>
        /// <param name="playerId">Only recompute this player's games. Every player when omitted.</param>
        /// <returns>200 OK with what the run changed.</returns>
        /// <remarks>
        /// The rank refresh already keeps the last week up to date on its own. This is the backfill for
        /// the history that predates the feature, and a way to rerun it after a change to the rules.
        /// Reads nothing from Riot.
        /// </remarks>
        [HttpPost]
        [Authorize(Roles = "gameon_admin")]
        [Route("rank-changes/recompute")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Recompute the LP won or lost in each ranked game.")]
        [SwaggerResponse(200, "Recomputation summary.", typeof(RecomputeLoLGameRankChangesResultDto))]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(403, "Not enough roles.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> RecomputeRankChanges(int? playerId = null)
        {
            return this.Ok(await this.mediator.Send(new RecomputeLoLGameRankChangesCommand { PlayerId = playerId }));
        }

        /// <summary>
        /// Recompute derived stats, rating pillars, overall rating, MVP and ACE for stored matches
        /// from the database alone. Reads nothing from Riot.
        /// </summary>
        /// <param name="since">Only recompute matches starting on or after this date (UTC). Every match when omitted.</param>
        /// <param name="playerId">Only recompute matches played by this player. Every match when omitted.</param>
        /// <param name="matchId">Only recompute this single match ID when provided.</param>
        /// <returns>200 OK with what the run changed.</returns>
        [HttpPost]
        [Authorize(Roles = "gameon_admin")]
        [Route("stats/recompute")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Recompute League of Legends match stats, ratings, and MVP/ACE from the database.")]
        [SwaggerResponse(200, "Recomputation summary.", typeof(RecomputeLoLGameStatsResultDto))]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(403, "Not enough roles.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> RecomputeStats(DateTime? since = null, int? playerId = null, string? matchId = null)
        {
            return this.Ok(await this.mediator.Send(new RecomputeLoLGameStatsCommand
            {
                Since = since,
                PlayerId = playerId,
                MatchId = matchId,
            }));
        }

        private IActionResult RiotImportResult(LoLGameImportStatus status)
        {
            if (status == LoLGameImportStatus.NotStored)
            {
                return this.NotFound();
            }

            var failure = LoLGameImportFailure.For(status);
            return failure is null
                ? this.NoContent()
                : this.StatusCode(failure.StatusCode, new { message = failure.Message, code = failure.Code });
        }

        private IActionResult CustomImportResult(ImportCustomLoLGameOutcome outcome)
            => outcome.Status switch
            {
                ImportCustomLoLGameStatus.Done => this.Ok(outcome.Result),
                ImportCustomLoLGameStatus.PlayerNotFound => this.NotFound(outcome.Message),
                ImportCustomLoLGameStatus.NotAParticipant => this.StatusCode(403, outcome.Message),
                ImportCustomLoLGameStatus.NotCustom => this.Conflict(outcome.Message),
                _ => this.BadRequest(outcome.Message),
            };
    }
}
