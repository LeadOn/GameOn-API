// <copyright file="INuzlolTradeService.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Services
{
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;

    /// <summary>
    /// Trades between two players' runs of one queue: a champion for a champion, gold on top.
    /// </summary>
    public interface INuzlolTradeService
    {
        /// <summary>
        /// The other players' runs a run may trade with: those in progress in its queue, with their champions.
        /// </summary>
        /// <param name="runId">Run ID.</param>
        /// <param name="playerId">The player asking, who must own the run.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The runs.</returns>
        Task<List<NuzlolTradePartnerDto>> Partners(int runId, int playerId, CancellationToken cancellationToken);

        /// <summary>
        /// Offers a trade to another player's run; nothing moves until it is accepted.
        /// </summary>
        /// <param name="runId">The run offering.</param>
        /// <param name="playerId">The player offering, who must own it.</param>
        /// <param name="request">The offer.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The run offering, its offers included.</returns>
        Task<NuzlolActionResultDto> Offer(int runId, int playerId, NuzlolTradeOfferRequest request, CancellationToken cancellationToken);

        /// <summary>
        /// Answers an offer: accept or refuse it (the run asked), or cancel it (the run offering).
        /// </summary>
        /// <param name="tradeId">Offer ID.</param>
        /// <param name="playerId">The player answering.</param>
        /// <param name="answer">accept, refuse or cancel.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The answering player's run.</returns>
        Task<NuzlolActionResultDto> Answer(int tradeId, int playerId, string answer, CancellationToken cancellationToken);
    }
}
