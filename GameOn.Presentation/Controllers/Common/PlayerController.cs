// <copyright file="PlayerController.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Presentation.Controllers.Common
{
    using GameOn.Application.Common.Players.Commands.SetPlayerArchived;
    using GameOn.Application.Common.Players.Commands.SetPokelolAccess;
    using GameOn.Application.Common.Players.Commands.UpdateConnectedPlayer;
    using GameOn.Application.Common.Players.Commands.UpdatePlayer;
    using GameOn.Application.Common.Players.Commands.UpdatePlayerProfilePicture;
    using GameOn.Application.Common.Players.Queries.GetAllPlayers;
    using GameOn.Application.Common.Players.Queries.GetConnectedPlayer;
    using GameOn.Application.Common.Players.Queries.GetPlayerById;
    using GameOn.Application.Common.Players.Queries.GetPlayerStats;
    using GameOn.Application.Common.Players.Queries.GetProfilePicture;
    using GameOn.Application.Common.Services;
    using GameOn.Common.DTOs;
    using GameOn.Common.DTOs.Common;
    using GameOn.Domain;
    using GameOn.External.NetworkStorage.Interfaces;
    using GameOn.Presentation.Classes;
    using MediatR;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Swashbuckle.AspNetCore.Annotations;

    /// <summary>
    /// Player Controller.
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class PlayerController : ControllerBase
    {
        private readonly ISender mediator;
        private readonly INetworkStorageService nsService;

        /// <summary>
        /// Initializes a new instance of the <see cref="PlayerController"/> class.
        /// </summary>
        /// <param name="mediator">MediatR interface, injected.</param>
        /// <param name="nsService">NetworkStorageService interface, injected.</param>
        public PlayerController(ISender mediator, INetworkStorageService nsService)
        {
            this.mediator = mediator;
            this.nsService = nsService;
        }

        /// <summary>
        /// Gets connected user from Database.
        /// </summary>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>200 OK with user account, 401 if not authorized, 500 if something bad happens.</returns>
        [HttpGet]
        [Authorize]
        [Route("me")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Gets current user profile.", Description = "Gets current user profile as stored in database. If the user account doesn't exists, it creates it automatically.")]
        [SwaggerResponse(200, "Current user profile.", typeof(Player))]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> GetConnected(CancellationToken cancellationToken)
        {
            var player = await this.mediator.Send(new GetConnectedPlayerQuery { ConnectedPlayer = this.User.GetConnectedPlayer() }, cancellationToken);

            // No player for a valid token: its subject cannot be stored (see GetConnectedPlayerQueryHandler).
            return player is null ? this.Unauthorized() : this.Ok(player);
        }

        /// <summary>
        /// Get a player by its ID.
        /// </summary>
        /// <param name="id">Player ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>200 OK with Player if found, 404 if not found.</returns>
        [HttpGet]
        [Route("{id:int}")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Get a player by its ID.", Description = "Get a player by its ID, and retrieve its information.")]
        [SwaggerResponse(200, "Player is found.", typeof(Player))]
        [SwaggerResponse(404, "Player not found.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var playerInDb = await this.mediator.Send(new GetPlayerByIdQuery { PlayerId = id }, cancellationToken);

            if (playerInDb is not null)
            {
                return this.Ok(playerInDb);
            }
            else
            {
                return this.NotFound();
            }
        }

        /// <summary>
        /// Get all players in database.
        /// </summary>
        /// <param name="archived">If true, get archived players.</param>
        /// <param name="includeSmurfs">If false, only primary accounts are returned. Defaults to true: smurf accounts are listed like any other, tagged with their owner's ID in <see cref="Player.PrimaryPlayerId"/>.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>200 OK with Player list.</returns>
        [HttpGet]
        [Route("")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Get all players in database.")]
        [SwaggerResponse(200, "Players in database.", typeof(List<Player>))]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> GetAll(bool? archived, bool? includeSmurfs, CancellationToken cancellationToken)
        {
            return this.Ok(await this.mediator.Send(new GetAllPlayersQuery { Archived = archived ?? false, IncludeSmurfs = includeSmurfs ?? true }, cancellationToken));
        }

        /// <summary>
        /// Get all player stats.
        /// </summary>
        /// <param name="playerId">Player ID.</param>
        /// <param name="seasonId">Season ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>200 OK with Player list.</returns>
        [HttpGet]
        [Route("{playerId}/stats")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Get all stats of a user.", Description = "Get all statistics for each platform of a user.")]
        [SwaggerResponse(200, "List of stats.", typeof(FifaPlayerStatsDto))]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> GetPlayerStats(int playerId, int? seasonId, CancellationToken cancellationToken)
        {
            return this.Ok(await this.mediator.Send(new GetPlayerStatsQuery { PlayerId = playerId, SeasonId = seasonId }, cancellationToken));
        }

        /// <summary>
        /// Update connected user.
        /// </summary>
        /// <param name="update"><see cref="UpdatePlayerDto"/>.</param>
        /// <returns>IActionResult object.</returns>
        [HttpPatch]
        [Authorize]
        [Route("me")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Update current user profile.", Description = "Updates current user profile in database.")]
        [SwaggerResponse(200, "Updated user profile.", typeof(Player))]
        [SwaggerResponse(400, "A field is too long, or the nickname is empty; nothing was saved.")]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(409, "Riot ID already used by another player, nothing was saved.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> UpdateConnectedUser([FromBody] UpdatePlayerDto update)
        {
            await this.mediator.Send(new GetConnectedPlayerQuery { ConnectedPlayer = this.User.GetConnectedPlayer() });

            update.KeycloakId = this.User.GetConnectedPlayer().KeycloakId;

            var result = await this.mediator.Send(new UpdateConnectedPlayerCommand { Player = update });

            return result.Status switch
            {
                RiotIdUpdateStatus.Updated => this.Ok(result.Player),
                RiotIdUpdateStatus.InvalidField => this.BadRequest(result.Problem),
                _ => this.Conflict("That Riot ID is already used by another player."),
            };
        }

        /// <summary>
        /// Update user (admin only).
        /// </summary>
        /// <param name="update"><see cref="UpdatePlayerDto"/>.</param>
        /// <returns>IActionResult object.</returns>
        [HttpPatch]
        [Authorize(Roles = "gameon_admin")]
        [Route("")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Update user profile (Admin only).", Description = "Updates user profile in database, only for admins.")]
        [SwaggerResponse(200, "Updated user profile.", typeof(Player))]
        [SwaggerResponse(400, "A field is too long, or the nickname is empty; nothing was saved.")]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> UpdateUser([FromBody] UpdatePlayerDto update)
        {
            var result = await this.mediator.Send(new UpdatePlayerCommand { Player = update });

            return result.Problem is null ? this.Ok(result.Value) : this.BadRequest(result.Problem);
        }

        /// <summary>
        /// Archive or restore a player (admin only).
        /// </summary>
        /// <param name="id">Player ID.</param>
        /// <param name="archived">True to archive the player, false to restore them.</param>
        /// <returns>IActionResult object.</returns>
        [HttpPatch]
        [Authorize(Roles = "gameon_admin")]
        [Route("{id:int}/archived")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Archive or restore a player (Admin only).", Description = "Only changes the archived flag, for every game: unlike PATCH /player, nothing else on the account is rewritten.")]
        [SwaggerResponse(200, "Archived flag updated.", typeof(Player))]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(403, "Not enough roles.")]
        [SwaggerResponse(404, "Player not found.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> SetArchived(int id, bool archived)
        {
            var playerInDb = await this.mediator.Send(new SetPlayerArchivedCommand { PlayerId = id, Archived = archived });

            if (playerInDb is null)
            {
                return this.NotFound();
            }

            return this.Ok(playerInDb);
        }

        /// <summary>
        /// Give a player access to PokeLoL or take it back (admin only).
        /// </summary>
        /// <param name="id">Player ID.</param>
        /// <param name="allowed">True to give access, false to take it back.</param>
        /// <returns>IActionResult object.</returns>
        [HttpPatch]
        [Authorize(Roles = "gameon_admin")]
        [Route("{id:int}/pokelol")]
        [Produces("application/json")]
        [SwaggerOperation(Summary = "Give a player access to PokeLoL or take it back (Admin only).", Description = "Nobody has access until an admin gives it, player by player. Without it every PokeLoL route answers 404 (no_access) and the player's runs stop taking games; given again, they leave out those played meanwhile.")]
        [SwaggerResponse(200, "Access updated.", typeof(Player))]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(403, "Not enough roles.")]
        [SwaggerResponse(404, "Player not found.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> SetPokelolAccess(int id, bool allowed)
        {
            var playerInDb = await this.mediator.Send(new SetPokelolAccessCommand { PlayerId = id, Allowed = allowed });

            return playerInDb is null ? this.NotFound() : this.Ok(playerInDb);
        }

        /// <summary>
        /// Gets profile picture from network attached storage.
        /// </summary>
        /// <param name="playerId">Player ID.</param>
        /// <param name="cancellationToken">Aborted when the client goes away.</param>
        /// <returns>File.</returns>
        [HttpGet]
        [Route("{playerId}/pp")]
        [SwaggerOperation(Summary = "Get player's profile picture from server.")]
        [SwaggerResponse(200, "Player's profile picture from server.", typeof(FileStreamResult))]
        [SwaggerResponse(404, "No profile picture found.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> GetPlayerProfilePicture(int playerId, CancellationToken cancellationToken)
        {
            var ppDto = await this.mediator.Send(new GetProfilePictureQuery { PlayerId = playerId }, cancellationToken);

            if (ppDto.FileStream is null)
            {
                return this.NotFound();
            }

            return this.File(ppDto.FileStream, this.nsService.GetContentType(ppDto.FileName));
        }

        /// <summary>
        /// Upload user profile picture.
        /// </summary>
        /// <param name="profilePicture">Profile picture file.</param>
        /// <returns>IActionResult.</returns>
        [HttpPost]
        [RequestSizeLimit(PictureFiles.MaxRequestBytes)]
        [Authorize]
        [Route("pp")]
        [SwaggerOperation(Summary = "Sends profile picture to a player.")]
        [SwaggerResponse(201, "Player's profile picture created on the server.", typeof(FileStreamResult))]
        [SwaggerResponse(401, "Unauthorized.")]
        [SwaggerResponse(406, "Wrong file format.")]
        [SwaggerResponse(413, "Picture larger than 5 MB.")]
        [SwaggerResponse(404, "No profile picture found.")]
        [SwaggerResponse(500, "Unknown error happened.")]
        public async Task<IActionResult> UpdateProfilePicture(IFormFile profilePicture)
        {
            if (profilePicture.Length > PictureFiles.MaxBytes)
            {
                return this.StatusCode(StatusCodes.Status413PayloadTooLarge, "The picture is larger than 5 MB.");
            }

            if (!CheckIfPictureFormatIsAuthorized(profilePicture.ContentType))
            {
                return this.StatusCode(406);
            }

            var currentPlayer = await this.mediator.Send(new GetConnectedPlayerQuery { ConnectedPlayer = this.User.GetConnectedPlayer() });

            if (currentPlayer is null)
            {
                return this.Unauthorized();
            }

            var status = await this.mediator.Send(new UpdatePlayerProfilePictureCommand { PlayerId = currentPlayer.Id, File = profilePicture });

            return status ? this.Created() : this.Problem();
        }

        /// <summary>
        /// Checks if file type is valid.
        /// </summary>
        /// <param name="contentType">File content type.</param>
        /// <returns>True if valid, false if not.</returns>
        private static bool CheckIfPictureFormatIsAuthorized(string contentType)
        {
            return contentType is "image/jpeg" or "image/png" or "image/gif" or "image/webp";
        }
    }
}
