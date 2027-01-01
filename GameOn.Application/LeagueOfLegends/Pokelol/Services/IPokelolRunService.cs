// <copyright file="IPokelolRunService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Domain;
    using GameOn.External.DataDragon.Models;

    /// <summary>
    /// Reads, changes and synchronises PokeLoL runs. Every change goes through the run's lock: load, act, write back.
    /// </summary>
    public interface IPokelolRunService
    {
        /// <summary>
        /// Reads what a context needs from outside (Data Dragon, OP.GG, Riot Universe), kept in memory after. Called before a run's
        /// lock is taken: nothing waits for them under it.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Once read.</returns>
        Task WarmUp(CancellationToken cancellationToken);

        /// <summary>
        /// Builds the engine context of a player: the patch data and the skins the player owns.
        /// </summary>
        /// <param name="playerId">Player ID.</param>
        /// <param name="puuid">Riot account the run follows; owned skins read on another account are not used.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The context.</returns>
        Task<PokelolContext> CreateContext(int playerId, string? puuid, CancellationToken cancellationToken);

        /// <summary>
        /// The player's latest rank in the queue of a mode (none in normal games).
        /// </summary>
        /// <param name="playerId">Player ID.</param>
        /// <param name="mode">Mode.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The rank, or null.</returns>
        Task<PokelolRank?> CurrentRank(int playerId, string mode, CancellationToken cancellationToken);

        /// <summary>
        /// Runs an action on a run owned by the player.
        /// </summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="playerId">The player acting, who must own the run.</param>
        /// <param name="keepUndo">False when the action draws something at random: undoing the last game would otherwise allow a redraw.</param>
        /// <param name="action">The action.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The run after the action, and its notifications.</returns>
        Task<PokelolActionResultDto> Act(int runId, int playerId, bool keepUndo, Func<PokelolRunState, PokelolContext, PokelolOutcome> action, CancellationToken cancellationToken);

        /// <summary>
        /// Brings the run back to where it stood before its last game, and keeps that game out for good.
        /// </summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="playerId">The player acting, who must own the run.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The run, and its notifications.</returns>
        Task<PokelolActionResultDto> Undo(int runId, int playerId, CancellationToken cancellationToken);

        /// <summary>
        /// Leaves a flower on a grave of another player's run, whatever became of the run.
        /// </summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="uid">UID of the fallen champion.</param>
        /// <param name="visitor">Who leaves it.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The run, as the visitor sees it.</returns>
        Task<PokelolRunDto> LeaveFlower(int runId, string uid, Player visitor, CancellationToken cancellationToken);

        /// <summary>
        /// Applies the games the run has not seen yet, in order.
        /// </summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="viewerId">The signed-in player, for the view returned.</param>
        /// <param name="refresh">Whether to ask Riot for new games first.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The run, and the notifications of the games applied.</returns>
        Task<PokelolActionResultDto> Sync(int runId, int? viewerId, bool refresh, CancellationToken cancellationToken);

        /// <summary>
        /// Applies the games the run has not seen yet, in order, for nobody in particular (the background job): the
        /// run's view, and the crew runs met in its games, are not worked out.
        /// </summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="refresh">Whether to ask Riot for new games first.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task SyncInBackground(int runId, bool refresh, CancellationToken cancellationToken);

        /// <summary>
        /// Draws the skins a run still waits for, once the owned skins of the account it is played on are known.
        /// Nothing is read beyond the run, nor written, when the run is played on another account or draws nothing.
        /// </summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="puuid">The account whose owned skins were just read, in its stored form.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Whether a skin was drawn (and the run saved).</returns>
        Task<bool> DrawPendingSkins(int runId, string puuid, CancellationToken cancellationToken);

        /// <summary>
        /// Reads a run.
        /// </summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="viewerId">The signed-in player, when there is one.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The run.</returns>
        Task<PokelolRunDto> View(int runId, int? viewerId, CancellationToken cancellationToken);

        /// <summary>
        /// Remembers what only the client tells of the game in progress, Riot's match data carrying none of it: the skins the
        /// enemies wear (a kill drop takes its victim's), the champion an armed Poké Ball captures, so the end of the game says
        /// the same, and whether it is played in autofill. Written only when it changed.
        /// </summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="seen">What the client told.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task RememberLiveSkins(int runId, PokelolLiveSkins seen, CancellationToken cancellationToken);

        /// <summary>
        /// Sets aside the run played in the same queue as a run set aside, before that one is taken back: one run
        /// is played per queue.
        /// </summary>
        /// <param name="runId">The run about to be taken back.</param>
        /// <param name="playerId">Its owner.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task ParkOthers(int runId, int playerId, CancellationToken cancellationToken);

        /// <summary>
        /// Checks the items held in the game in progress against the build of the champion played, and remembers
        /// since when items outside it are held (<see cref="PokelolEngine.CheckLiveItems"/>).
        /// </summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="championKey">Numeric key of the champion played.</param>
        /// <param name="gameId">Game in progress.</param>
        /// <param name="gameTime">Game time, in seconds.</param>
        /// <param name="items">Items held.</param>
        /// <param name="catalog">Data Dragon catalog.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The warning to show, null when there is none.</returns>
        Task<PokelolLiveItemWarning?> CheckLiveItems(int runId, string championKey, string gameId, int gameTime, List<int> items, DataDragonCatalog catalog, CancellationToken cancellationToken);
    }
}
