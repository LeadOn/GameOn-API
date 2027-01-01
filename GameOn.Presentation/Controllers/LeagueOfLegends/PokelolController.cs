// <copyright file="PokelolController.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Controllers.LeagueOfLegends
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Commands.ActOnPokelolRun;
    using GameOn.Application.LeagueOfLegends.Pokelol.Commands.AnswerPokelolTrade;
    using GameOn.Application.LeagueOfLegends.Pokelol.Commands.CreatePokelolRun;
    using GameOn.Application.LeagueOfLegends.Pokelol.Commands.EditPokelolRun;
    using GameOn.Application.LeagueOfLegends.Pokelol.Commands.FlowerPokelolGrave;
    using GameOn.Application.LeagueOfLegends.Pokelol.Commands.OfferPokelolTrade;
    using GameOn.Application.LeagueOfLegends.Pokelol.Commands.SetPokelolOwnedSkins;
    using GameOn.Application.LeagueOfLegends.Pokelol.Commands.SyncPokelolRun;
    using GameOn.Application.LeagueOfLegends.Pokelol.Commands.UpgradePokelolRun;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolAdminRun;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolAdminRuns;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolEggPreview;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolGameLinks;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolLeaderboard;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolLiveStatus;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolMe;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolMeta;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolPlayerRuns;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolPokedex;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolRun;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolTradePartners;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Presentation.Classes;
    using MediatR;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Swashbuckle.AspNetCore.Annotations;

    /// <summary>
    /// PokeLoL: a Pokémon-style survival challenge played on the crew's real games, open to the players an
    /// admin allowed one by one. They read every run and play their own.
    /// </summary>
    [ApiController]
    [Route("lol/[controller]")]
    [PokelolErrors]
    [PokelolOpen]
    public class PokelolController : ControllerBase
    {
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="PokelolController"/> class.
        /// </summary>
        /// <param name="mediator">Mediator.</param>
        public PokelolController(ISender mediator)
        {
            this.mediator = mediator;
        }

        /// <summary>
        /// Gets the patch data and rules PokeLoL renders.
        /// </summary>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The meta.</returns>
        [HttpGet("meta")]
        [PokelolAdminPass]
        [SwaggerOperation(Summary = "Champions, items, keystones, shop and default rules.")]
        public async Task<ActionResult<PokelolMetaDto>> GetMeta(CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetPokelolMetaQuery(), cancellationToken));

        /// <summary>
        /// Gets the signed-in player's PokeLoL state.
        /// </summary>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The player's runs and defaults.</returns>
        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<PokelolMeDto>> GetMe(CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetPokelolMeQuery { ConnectedPlayer = this.User.GetConnectedPlayer(), IsAdmin = this.User.IsInRole("gameon_admin") }, cancellationToken));

        /// <summary>
        /// Stores the skins the signed-in player owns, read from the League client by the local bridge. Open even while
        /// PokeLoL is closed, and without access to it: the profile's collection reads them too.
        /// </summary>
        /// <param name="request">Skins.</param>
        /// <returns>The player's PokeLoL state, 204 without access to it.</returns>
        [HttpPost("me/skins")]
        [PokelolAlwaysOpen]
        [Authorize]
        public async Task<ActionResult<PokelolMeDto>> SetSkins([FromBody] PokelolOwnedSkinsRequest request)
        {
            var me = await this.mediator.Send(new SetPokelolOwnedSkinsCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), IsAdmin = this.User.IsInRole("gameon_admin"), Request = request });

            return me is null ? this.NoContent() : this.Ok(me);
        }

        /// <summary>
        /// What the game in progress means for the signed-in player's run.
        /// </summary>
        /// <param name="request">Game in progress.</param>
        /// <returns>Whether it counts, and the drops already earned.</returns>
        [HttpPost("me/live")]
        [Authorize]
        public async Task<ActionResult<PokelolLiveStatusDto>> Live([FromBody] PokelolLiveRequestDto request)
            => this.Ok(await this.mediator.Send(new GetPokelolLiveStatusQuery { ConnectedPlayer = this.User.GetConnectedPlayer(), Live = request }));

        /// <summary>
        /// Gets the crew's survival leaderboard.
        /// </summary>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The leaderboard.</returns>
        [HttpGet("leaderboard")]
        public async Task<ActionResult<List<PokelolLeaderboardEntryDto>>> GetLeaderboard(CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetPokelolLeaderboardQuery(), cancellationToken));

        /// <summary>
        /// Gets a player's runs.
        /// </summary>
        /// <param name="playerId">Player ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The runs, latest first.</returns>
        [HttpGet("player/{playerId:int}/runs")]
        public async Task<ActionResult<List<PokelolRunCardDto>>> GetPlayerRuns(int playerId, CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetPokelolPlayerRunsQuery { PlayerId = playerId }, cancellationToken));

        /// <summary>
        /// Gets a player's Pokédex: every champion they had over all their runs, and what they did with it.
        /// </summary>
        /// <param name="playerId">Player ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>Whose it is and the champions they had; no content for an unknown player, or one without access to PokeLoL.</returns>
        [HttpGet("player/{playerId:int}/pokedex")]
        public async Task<ActionResult<PokelolPokedexDto?>> GetPokedex(int playerId, CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetPokelolPokedexQuery { PlayerId = playerId }, cancellationToken));

        /// <summary>
        /// Gets the PokeLoL runs that recorded some crew games.
        /// </summary>
        /// <param name="matchIds">Match IDs, repeated or comma-separated (at most 50 are read).</param>
        /// <param name="playerId">LoL account to keep to, or none for every crew account in those games.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>One entry per run and game, in the order the match IDs were given.</returns>
        [HttpGet("games")]
        [SwaggerOperation(Summary = "Which runs recorded these games, with each game's record in the run.")]
        public async Task<ActionResult<List<PokelolGameLinkDto>>> GetGameLinks([FromQuery] List<string> matchIds, [FromQuery] int? playerId, CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetPokelolGameLinksQuery { MatchIds = matchIds, PlayerId = playerId }, cancellationToken));

        /// <summary>
        /// Gets a run.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The run.</returns>
        [HttpGet("runs/{id:int}")]
        public async Task<ActionResult<PokelolRunDto>> GetRun(int id, CancellationToken cancellationToken)
        {
            var viewer = this.User.Identity?.IsAuthenticated == true ? this.User.GetConnectedPlayer() : null;
            return this.Ok(await this.mediator.Send(new GetPokelolRunQuery { RunId = id, ConnectedPlayer = viewer }, cancellationToken));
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
        public async Task<ActionResult<PokelolEggPreviewDto>> GetEggPreview(int id, [FromQuery] List<string> parents, CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetPokelolEggPreviewQuery { RunId = id, Parents = parents }, cancellationToken));

        /// <summary>
        /// Starts a new run; the run being played is archived. Rules sent by a player who is not an admin are ignored.
        /// </summary>
        /// <param name="request">Mode and rules.</param>
        /// <returns>The new run.</returns>
        [HttpPost("runs")]
        [Authorize]
        public async Task<ActionResult<PokelolRunDto>> CreateRun([FromBody] PokelolCreateRunRequest request)
            => this.Ok(await this.mediator.Send(new CreatePokelolRunCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), IsAdmin = this.User.IsInRole("gameon_admin"), Request = request }));

        /// <summary>
        /// Applies the games the run has not seen yet.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="refresh">Ask Riot for new games first.</param>
        /// <returns>The run and its notifications.</returns>
        [HttpPost("runs/{id:int}/sync")]
        [Authorize]
        public async Task<ActionResult<PokelolActionResultDto>> Sync(int id, bool refresh = false)
            => this.Ok(await this.mediator.Send(new SyncPokelolRunCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), RunId = id, Refresh = refresh }));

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
        public async Task<ActionResult<PokelolActionResultDto>> Act(int id, string name, [FromBody] PokelolActionRequest? request)
            => this.Ok(await this.mediator.Send(new ActOnPokelolRunCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), IsAdmin = this.User.IsInRole("gameon_admin"), RunId = id, Action = name, Request = request ?? new PokelolActionRequest() }));

        /// <summary>
        /// Leaves a flower on a grave of another player's run: one per player, for nothing but the gesture.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="uid">UID of the fallen champion.</param>
        /// <returns>The run.</returns>
        [HttpPost("runs/{id:int}/flowers/{uid}")]
        [Authorize]
        public async Task<ActionResult<PokelolRunDto>> LeaveFlower(int id, string uid)
            => this.Ok(await this.mediator.Send(new FlowerPokelolGraveCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), RunId = id, Uid = uid }));

        /// <summary>
        /// The other players' runs a run of the signed-in player may trade with: in progress, in the same queue.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The runs, with their champions.</returns>
        [HttpGet("runs/{id:int}/trade-partners")]
        [Authorize]
        public async Task<ActionResult<List<PokelolTradePartnerDto>>> GetTradePartners(int id, CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetPokelolTradePartnersQuery { ConnectedPlayer = this.User.GetConnectedPlayer(), RunId = id }, cancellationToken));

        /// <summary>
        /// Offers a trade to another player's run: a champion for a champion, gold on top. Nothing moves until accepted.
        /// </summary>
        /// <param name="id">The run offering.</param>
        /// <param name="request">The offer.</param>
        /// <returns>The run offering, its offers included.</returns>
        [HttpPost("runs/{id:int}/trades")]
        [Authorize]
        public async Task<ActionResult<PokelolActionResultDto>> OfferTrade(int id, [FromBody] PokelolTradeOfferRequest request)
            => this.Ok(await this.mediator.Send(new OfferPokelolTradeCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), RunId = id, Request = request }));

        /// <summary>
        /// Answers a trade offer: `accept` or `refuse` for the run asked, `cancel` for the run offering.
        /// </summary>
        /// <param name="tradeId">Offer ID.</param>
        /// <param name="answer">accept, refuse or cancel.</param>
        /// <returns>The answering player's run.</returns>
        [HttpPost("trades/{tradeId:int}/{answer}")]
        [Authorize]
        public async Task<ActionResult<PokelolActionResultDto>> AnswerTrade(int tradeId, string answer)
            => this.Ok(await this.mediator.Send(new AnswerPokelolTradeCommand { ConnectedPlayer = this.User.GetConnectedPlayer(), TradeId = tradeId, Answer = answer }));

        /// <summary>
        /// Lists every run, any status, the latest changed first. Admins only.
        /// </summary>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The runs.</returns>
        [HttpGet("admin/runs")]
        [PokelolAdminPass]
        [Authorize(Roles = "gameon_admin")]
        public async Task<ActionResult<List<PokelolAdminRunDto>>> GetAdminRuns(CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetPokelolAdminRunsQuery(), cancellationToken));

        /// <summary>
        /// Gets a run with its whole document, to edit it. Admins only.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>The run and its document.</returns>
        [HttpGet("admin/runs/{id:int}")]
        [PokelolAdminPass]
        [Authorize(Roles = "gameon_admin")]
        public async Task<ActionResult<PokelolAdminRunDocumentDto>> GetAdminRun(int id, CancellationToken cancellationToken)
            => this.Ok(await this.mediator.Send(new GetPokelolAdminRunQuery { RunId = id }, cancellationToken));

        /// <summary>
        /// Replaces a run's document, for the cases the rules did not foresee. Admins only. Refused (409) when the run
        /// document changed since it was read (its revision), or when it would make two runs played in one queue; the undo point is dropped.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="request">The document, when it was read and why.</param>
        /// <returns>The run as stored.</returns>
        [HttpPut("admin/runs/{id:int}")]
        [PokelolAdminPass]
        [Authorize(Roles = "gameon_admin")]
        public async Task<ActionResult<PokelolAdminRunDocumentDto>> EditRun(int id, [FromBody] PokelolAdminRunEditRequest request)
            => this.Ok(await this.mediator.Send(new EditPokelolRunCommand { RunId = id, Request = request }));

        /// <summary>
        /// Upgrades an existing run to a newer rules version (current version by default), adapting its rules, gold
        /// economy, champion HP, pace counters and incubating eggs so the target rules apply going forward and the run
        /// ranks under them. Admins only.
        /// </summary>
        /// <param name="id">Run ID.</param>
        /// <param name="request">Optional target version, revision guard and journal reason.</param>
        /// <returns>The upgraded run document and the list of adjustments applied.</returns>
        [HttpPost("admin/runs/{id:int}/upgrade")]
        [PokelolAdminPass]
        [Authorize(Roles = "gameon_admin")]
        public async Task<ActionResult<PokelolAdminRunUpgradeResultDto>> UpgradeRun(int id, [FromBody] PokelolAdminRunUpgradeRequest? request)
            => this.Ok(await this.mediator.Send(new UpgradePokelolRunCommand { RunId = id, Request = request ?? new PokelolAdminRunUpgradeRequest() }));
    }
}
