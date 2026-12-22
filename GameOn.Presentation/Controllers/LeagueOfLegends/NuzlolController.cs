// <copyright file="NuzlolController.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Controllers.LeagueOfLegends
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Commands.ActOnNuzlolRun;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Commands.AnswerNuzlolTrade;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Commands.CreateNuzlolRun;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Commands.EditNuzlolRun;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Commands.OfferNuzlolTrade;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Commands.SetNuzlolOwnedSkins;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Commands.SyncNuzlolRun;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolAdminRun;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolAdminRuns;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolEggPreview;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolGameLinks;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolLeaderboard;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolLiveStatus;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolMe;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolMeta;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolPlayerRuns;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolRun;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolTradePartners;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Presentation.Classes;
    using MediatR;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Swashbuckle.AspNetCore.Annotations;

    /// <summary>
    /// NuzLoL: a League Nuzlocke played on the crew's real games. Runs are readable by anyone, played by their owner.
    /// </summary>
    [ApiController]
    [Route("lol/[controller]")]
    [NuzlolErrors]
    [NuzlolOpen]
    public class NuzlolController : ControllerBase
    {
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="NuzlolController"/> class.
        /// </summary>
        /// <param name="mediator">Mediator.</param>
        public NuzlolController(ISender mediator)
        {
            this.mediator = mediator;
        }

        /// <summary>
        /// Gets the patch data and rules NuzLoL renders.
        /// </summary>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The meta.</returns>
        [HttpGet("meta")]
        [SwaggerOperation(Summary = "Champions, items, keystones, shop and default rules.")]
        public async Task<ActionResult<NuzlolMetaDto>> GetMeta(CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetNuzlolMetaQuery(), cancellationToken));

        /// <summary>
        /// Gets the signed-in player's NuzLoL state.
        /// </summary>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The player's runs and defaults.</returns>
        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<NuzlolMeDto>> GetMe(CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetNuzlolMeQuery { ConnectedPlayer = this.User.GetConnectedPlayer(), IsAdmin = this.User.IsInRole("gameon_admin") }, cancellationToken));

        /// <summary>
        /// Stores the skins the signed-in player owns, read from the League client by the local bridge. Open even while
        /// NuzLoL is closed: the profile's collection reads them too.
        /// </summary>
        /// <param name="request">Skins.</param>
        /// <returns>The player's NuzLoL state.</returns>
        [HttpPost("me/skins")]
        [NuzlolAlwaysOpen]
        [Authorize]
        public async Task<ActionResult<NuzlolMeDto>> SetSkins([FromBody] NuzlolOwnedSkinsRequest request)
            => this.Ok(await this.mediator.Send(new SetNuzlolOwnedSkinsCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), IsAdmin = this.User.IsInRole("gameon_admin"), Request = request }));

        /// <summary>
        /// What the game in progress means for the signed-in player's run.
        /// </summary>
        /// <param name="request">Game in progress.</param>
        /// <returns>Whether it counts, and the drops already earned.</returns>
        [HttpPost("me/live")]
        [Authorize]
        public async Task<ActionResult<NuzlolLiveStatusDto>> Live([FromBody] NuzlolLiveRequestDto request)
            => this.Ok(await this.mediator.Send(new GetNuzlolLiveStatusQuery { ConnectedPlayer = this.User.GetConnectedPlayer(), Live = request }));

        /// <summary>
        /// Gets the crew's survival leaderboard.
        /// </summary>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The leaderboard.</returns>
        [HttpGet("leaderboard")]
        public async Task<ActionResult<List<NuzlolLeaderboardEntryDto>>> GetLeaderboard(CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetNuzlolLeaderboardQuery(), cancellationToken));

        /// <summary>
        /// Gets a player's runs.
        /// </summary>
        /// <param name="playerId">Player ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The runs, latest first.</returns>
        [HttpGet("player/{playerId:int}/runs")]
        public async Task<ActionResult<List<NuzlolRunCardDto>>> GetPlayerRuns(int playerId, CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetNuzlolPlayerRunsQuery { PlayerId = playerId }, cancellationToken));

        /// <summary>
        /// Gets the NuzLoL runs that recorded some crew games.
        /// </summary>
        /// <param name="matchIds">Match IDs, repeated or comma-separated (at most 50 are read).</param>
        /// <param name="playerId">LoL account to keep to, or none for every crew account in those games.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>One entry per run and game, in the order the match IDs were given.</returns>
        [HttpGet("games")]
        [SwaggerOperation(Summary = "Which runs recorded these games, with each game's record in the run.")]
        public async Task<ActionResult<List<NuzlolGameLinkDto>>> GetGameLinks([FromQuery] List<string> matchIds, [FromQuery] int? playerId, CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetNuzlolGameLinksQuery { MatchIds = matchIds, PlayerId = playerId }, cancellationToken));

        /// <summary>
        /// Gets a run.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The run.</returns>
        [HttpGet("runs/{id:int}")]
        public async Task<ActionResult<NuzlolRunDto>> GetRun(int id, CancellationToken cancellationToken)
        {
            var viewer = this.User.Identity?.IsAuthenticated == true ? this.User.GetConnectedPlayer() : null;
            return this.Ok(await this.mediator.Send(new GetNuzlolRunQuery { RunId = id, ConnectedPlayer = viewer }, cancellationToken));
        }

        /// <summary>
        /// What an egg from the parents chosen so far could hatch in a run, by the rule its buy applies. Draws nothing.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="parents">The UIDs of the parents chosen: one or two.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The preview.</returns>
        [HttpGet("runs/{id:int}/eggs/preview")]
        [SwaggerOperation(Summary = "The champions an egg from these parents could hatch (400 when a parent may not be one, 503 without positions and regions).")]
        public async Task<ActionResult<NuzlolEggPreviewDto>> GetEggPreview(int id, [FromQuery] List<string> parents, CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetNuzlolEggPreviewQuery { RunId = id, Parents = parents }, cancellationToken));

        /// <summary>
        /// Starts a new run; the run being played is archived. Rules sent by a player who is not an admin are ignored.
        /// </summary>
        /// <param name="request">Mode and rules.</param>
        /// <returns>The new run.</returns>
        [HttpPost("runs")]
        [Authorize]
        public async Task<ActionResult<NuzlolRunDto>> CreateRun([FromBody] NuzlolCreateRunRequest request)
            => this.Ok(await this.mediator.Send(new CreateNuzlolRunCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), IsAdmin = this.User.IsInRole("gameon_admin"), Request = request }));

        /// <summary>
        /// Applies the games the run has not seen yet.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="refresh">Ask Riot for new games first.</param>
        /// <returns>The run and its notifications.</returns>
        [HttpPost("runs/{id:int}/sync")]
        [Authorize]
        public async Task<ActionResult<NuzlolActionResultDto>> Sync(int id, bool refresh = false)
            => this.Ok(await this.mediator.Send(new SyncNuzlolRunCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), RunId = id, Refresh = refresh }));

        /// <summary>
        /// Acts on a run the signed-in player owns. Changing its rules is reserved to admins.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="name">Action name (`starter`, `spin`, `buy`…). Not `{action}`: that route value is reserved by
        /// ASP.NET Core and only ever matches the method's own name, so every real action answered 404.</param>
        /// <param name="request">Its parameters.</param>
        /// <returns>The run and its notifications.</returns>
        [HttpPost("runs/{id:int}/actions/{name}")]
        [Authorize]
        public async Task<ActionResult<NuzlolActionResultDto>> Act(int id, string name, [FromBody] NuzlolActionRequest? request)
            => this.Ok(await this.mediator.Send(new ActOnNuzlolRunCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), IsAdmin = this.User.IsInRole("gameon_admin"), RunId = id, Action = name, Request = request ?? new NuzlolActionRequest() }));

        /// <summary>
        /// The other players' runs a run of the signed-in player may trade with: in progress, in the same queue.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The runs, with their champions.</returns>
        [HttpGet("runs/{id:int}/trade-partners")]
        [Authorize]
        public async Task<ActionResult<List<NuzlolTradePartnerDto>>> GetTradePartners(int id, CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetNuzlolTradePartnersQuery { ConnectedPlayer = this.User.GetConnectedPlayer(), RunId = id }, cancellationToken));

        /// <summary>
        /// Offers a trade to another player's run: a champion for a champion, gold on top. Nothing moves until accepted.
        /// </summary>
        /// <param name="id">The run offering.</param>
        /// <param name="request">The offer.</param>
        /// <returns>The run offering, its offers included.</returns>
        [HttpPost("runs/{id:int}/trades")]
        [Authorize]
        public async Task<ActionResult<NuzlolActionResultDto>> OfferTrade(int id, [FromBody] NuzlolTradeOfferRequest request)
            => this.Ok(await this.mediator.Send(new OfferNuzlolTradeCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), RunId = id, Request = request }));

        /// <summary>
        /// Answers a trade offer: `accept` or `refuse` for the run asked, `cancel` for the run offering.
        /// </summary>
        /// <param name="tradeId">Offer ID.</param>
        /// <param name="answer">accept, refuse or cancel.</param>
        /// <returns>The answering player's run.</returns>
        [HttpPost("trades/{tradeId:int}/{answer}")]
        [Authorize]
        public async Task<ActionResult<NuzlolActionResultDto>> AnswerTrade(int tradeId, string answer)
            => this.Ok(await this.mediator.Send(new AnswerNuzlolTradeCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), TradeId = tradeId, Answer = answer }));

        /// <summary>
        /// Lists every run, any status, the latest changed first. Admins only.
        /// </summary>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The runs.</returns>
        [HttpGet("admin/runs")]
        [Authorize(Roles = "gameon_admin")]
        public async Task<ActionResult<List<NuzlolAdminRunDto>>> GetAdminRuns(CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetNuzlolAdminRunsQuery(), cancellationToken));

        /// <summary>
        /// Gets a run with its whole document, to edit it. Admins only.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The run and its document.</returns>
        [HttpGet("admin/runs/{id:int}")]
        [Authorize(Roles = "gameon_admin")]
        public async Task<ActionResult<NuzlolAdminRunDocumentDto>> GetAdminRun(int id, CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetNuzlolAdminRunQuery { RunId = id }, cancellationToken));

        /// <summary>
        /// Replaces a run's document, for the cases the rules did not foresee. Admins only. Refused (409) when the run
        /// document changed since it was read (its revision), or when it would make two runs played in one queue; the undo point is dropped.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="request">The document, when it was read and why.</param>
        /// <returns>The run as stored.</returns>
        [HttpPut("admin/runs/{id:int}")]
        [Authorize(Roles = "gameon_admin")]
        public async Task<ActionResult<NuzlolAdminRunDocumentDto>> EditRun(int id, [FromBody] NuzlolAdminRunEditRequest request)
            => this.Ok(await this.mediator.Send(new EditNuzlolRunCommand { RunId = id, Request = request }));
    }
}
