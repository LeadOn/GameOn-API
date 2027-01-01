// <copyright file="LoLMatchFetcher.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Services
{
    using System.Net;
    using GameOn.Common.Interfaces;
    using GameOn.External.Common.Exceptions;
    using GameOn.External.RiotGames.Interfaces;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Reads a game from match-v5 and sorts its failures.
    /// </summary>
    /// <remarks>
    /// Riot documents 403 as making no difference between an invalid key and any other refusal, and does not guarantee a
    /// body. A 403 is therefore only held against the game once Riot, right after it, served another game through the same
    /// route with the same key, then refused this one again. Anything short of that leaves the client free to retry: giving
    /// up on a good game would lose it.
    /// </remarks>
    public class LoLMatchFetcher : ILoLMatchFetcher
    {
        private readonly IApplicationDbContext context;
        private readonly IMatchService matchService;
        private readonly ILogger<LoLMatchFetcher> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="LoLMatchFetcher"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="matchService">Riot Games Match Service, injected.</param>
        /// <param name="logger">Logger, injected.</param>
        public LoLMatchFetcher(IApplicationDbContext context, IMatchService matchService, ILogger<LoLMatchFetcher> logger)
        {
            this.context = context;
            this.matchService = matchService;
            this.logger = logger;
        }

        /// <inheritdoc />
        public async Task<LoLMatchFetch> Fetch(string matchId, CancellationToken cancellationToken)
        {
            var (match, status) = await this.Read(matchId, () => this.matchService.GetGameById(matchId, cancellationToken), cancellationToken);
            if (match is null)
            {
                return this.Failed(matchId, status);
            }

            var (timeline, timelineStatus) = await this.Read(matchId, () => this.matchService.GetGameTimelineById(matchId, cancellationToken), cancellationToken);
            return timeline is null
                ? this.Failed(matchId, timelineStatus)
                : new LoLMatchFetch(LoLGameImportStatus.Done, match, timeline);
        }

        /// <summary>
        /// Asks Riot once, and turns its failure into a status. <see cref="LoLGameImportStatus.Refused"/> only means "403"
        /// here: <see cref="Read"/> is what confirms it.
        /// </summary>
        private static async Task<(T? Value, LoLGameImportStatus Status)> Ask<T>(Func<Task<T>> call, CancellationToken cancellationToken)
            where T : class
        {
            try
            {
                var value = await call();
                return (value, value is null ? LoLGameImportStatus.NotAvailableYet : LoLGameImportStatus.Done);
            }
            catch (ExternalApiException ex)
            {
                return (null, ex.StatusCode switch
                {
                    HttpStatusCode.Forbidden => LoLGameImportStatus.Refused,
                    HttpStatusCode.Unauthorized => LoLGameImportStatus.KeyUnconfirmed,
                    HttpStatusCode.NotFound => LoLGameImportStatus.NotAvailableYet,
                    HttpStatusCode.TooManyRequests => LoLGameImportStatus.RateLimited,
                    _ => LoLGameImportStatus.RiotError,
                });
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
            {
                // An HttpClient timeout is an OperationCanceledException too, hence the test on the token.
                return (null, LoLGameImportStatus.Unreachable);
            }
        }

        private async Task<(T? Value, LoLGameImportStatus Status)> Read<T>(string matchId, Func<Task<T>> call, CancellationToken cancellationToken)
            where T : class
        {
            var first = await Ask(call, cancellationToken);
            if (first.Status != LoLGameImportStatus.Refused)
            {
                return first;
            }

            var witnessId = await this.FindWitness(matchId, cancellationToken);
            if (witnessId is null)
            {
                return (null, LoLGameImportStatus.KeyUnconfirmed);
            }

            var (_, witness) = await Ask(() => this.matchService.GetGameById(witnessId, cancellationToken), cancellationToken);
            return witness switch
            {
                // The key works: a second refusal is about this game, and a success means that the first one was a hiccup.
                LoLGameImportStatus.Done => await Ask(call, cancellationToken),

                // Riot is failing altogether, which says nothing of the game.
                LoLGameImportStatus.RateLimited or LoLGameImportStatus.RiotError or LoLGameImportStatus.Unreachable => (null, witness),
                _ => (null, LoLGameImportStatus.KeyUnconfirmed),
            };
        }

        /// <summary>
        /// Gets the latest game Riot is known to have served: complete, and not a custom one, which comes from a League client.
        /// </summary>
        private async Task<string?> FindWitness(string matchId, CancellationToken cancellationToken)
            => await this.context.LeagueOfLegendsGames
                .AsNoTracking()
                .Where(x => x.MatchId != matchId
                    && x.GameVersion != null
                    && x.GameVersion != string.Empty
                    && x.QueueId > 0
                    && x.QueueId < LoLCustomGameImportPolicy.FirstCustomQueueId)
                .OrderByDescending(x => x.GameStart)
                .Select(x => x.MatchId)
                .FirstOrDefaultAsync(cancellationToken);

        private LoLMatchFetch Failed(string matchId, LoLGameImportStatus status)
        {
            // One line, without the exception: its stack says nothing more, and a client may retry for hours.
            if (status == LoLGameImportStatus.Refused)
            {
                this.logger.LogWarning("Riot refuses game {MatchId} (403) while it serves others with the same key: not imported.", matchId);
            }
            else
            {
                this.logger.LogWarning("Game {MatchId} could not be read from Riot ({Status}): not imported, can be retried.", matchId, status);
            }

            return new LoLMatchFetch(status);
        }
    }
}
