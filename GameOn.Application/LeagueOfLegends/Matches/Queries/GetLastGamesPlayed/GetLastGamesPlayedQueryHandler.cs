// <copyright file="GetLastGamesPlayedQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Queries.GetLastGamesPlayed
{
    using GameOn.Application.Common.Players.Services;
    using GameOn.Application.LeagueOfLegends.Matches.Commands.ImportLoLGames;
    using GameOn.Common.DTOs.Common;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using GameOn.External.RiotGames.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetLastGamesPlayedQueryHandler class.
    /// </summary>
    public class GetLastGamesPlayedQueryHandler : IRequestHandler<GetLastGamesPlayedQuery, ListResultDto<LoLGame>?>
    {
        private readonly IApplicationDbContext context;
        private readonly IMatchService matchService;
        private readonly ISender mediator;
        private readonly IRefreshThrottle refreshThrottle;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetLastGamesPlayedQueryHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="matchService">IMatchService, injected.</param>
        /// <param name="mediator">Mediator, injected.</param>
        /// <param name="refreshThrottle">Refresh delays of visitors, injected.</param>
        public GetLastGamesPlayedQueryHandler(IApplicationDbContext context, IMatchService matchService, ISender mediator, IRefreshThrottle refreshThrottle)
        {
            this.context = context;
            this.matchService = matchService;
            this.mediator = mediator;
            this.refreshThrottle = refreshThrottle;
        }

        /// <inheritdoc />
        public async Task<ListResultDto<LoLGame>?> Handle(GetLastGamesPlayedQuery request, CancellationToken cancellationToken)
        {
            // Both routes are anonymous: a page below 1 made a negative Skip (500), and the size had no ceiling.
            var page = Math.Max(1, request.Page);
            var size = Math.Clamp(request.NumberOfResults, 1, 50);

            var query = this.context.LeagueOfLegendsGames.AsQueryable();

            if (request.PlayerId is null)
            {
                // The crew's game history, so a game only belongs here if at least one account matching the
                // two flags below played it. Games imported for an account that has since left the crew
                // stay in the database and on that account's own profile (the PlayerId branch below), they
                // just stop showing up in the shared history. A game played by a crew member alongside an
                // account outside the crew is still a crew game and stays.
                // The flags decide whether a game is *listed*, never which participants it carries: a
                // listed game always ships its full roster, smurfs and outsiders included.
                // Both conditions live inside one Any on purpose. Split into two Where clauses they would
                // mean "some participant is in the crew AND some participant is a primary account", which
                // two different people satisfy -- not "one account is both", which is the question asked.
                var includeSmurfs = request.IncludeSmurfs;
                var includeOutOfCrew = request.IncludeOutOfCrew;

                query = query.Include(x => x.LeagueOfLegendsGameParticipants).ThenInclude(y => y.Stats)
                    .Include(x => x.LeagueOfLegendsGameParticipants).ThenInclude(y => y.Challenges)
                    .Include(x => x.LeagueOfLegendsGameParticipants).ThenInclude(y => y.RankChange)
                    .Where(x => x.LeagueOfLegendsGameParticipants.Any(y => y.PlayerId != null
                        && (includeOutOfCrew || y.Player.InCrew)
                        && (includeSmurfs || y.Player.PrimaryPlayerId == null)));

                if (request.RankedGamesOnly == true)
                {
                    query = query.Where(x => x.Queue != null && x.Queue.Description != null && x.Queue.Description.Contains("Rank"));
                }

                if (request.QueueIds is { Count: > 0 })
                {
                    query = query.Where(x => x.QueueId.HasValue && request.QueueIds.Contains(x.QueueId.Value));
                }

                if (request.StartDate.HasValue)
                {
                    query = query.Where(x => x.GameStart >= request.StartDate.Value);
                }

                if (request.EndDate.HasValue)
                {
                    query = query.Where(x => x.GameStart <= request.EndDate.Value);
                }

                var count = await query.CountAsync(cancellationToken);
                var resultsFromDb = await query
                    .OrderByDescending(x => x.GameStart)
                    .Skip((page - 1) * size)
                    .Take(size)
                    .ToListAsync(cancellationToken);

                return new ListResultDto<LoLGame>
                {
                    Page = page,
                    Results = resultsFromDb,
                    ResultsPerPage = size,
                    Total = count,
                };
            }

            // Getting player in database
            var playerInDb = await this.context.Players.FirstOrDefaultAsync(x => x.Id == request.PlayerId && x.RiotGamesPUUID != null, cancellationToken);

            if (playerInDb == null)
            {
                return null;
            }
            else
            {
                // Reading the list brings the account's latest games in first, but at most once per delay: every
                // page turn and every visitor used to cost a Riot call, outside the jobs' budget.
                if (this.refreshThrottle.TryClaim(RefreshThrottle.LoLGames(playerInDb.Id), RefreshThrottle.PlayerCooldown, DateTime.UtcNow))
                {
                    // Getting IDs from Riot Games API
                    var matchesFromRiot = await this.matchService.GetLastGamesPlayed(playerInDb.RiotGamesPUUID ?? throw new NotImplementedException(), cancellationToken);

                    // Updating those games in database. Not cancelled with the request: the batch goes to its end. A game
                    // Riot does not serve is only missing from the list, whatever the import answers.
                    await this.mediator.Send(new ImportLoLGamesCommand { MatchIDs = matchesFromRiot.ToList(), Player = playerInDb });
                }

                query = query.Include(x => x.LeagueOfLegendsGameParticipants).ThenInclude(y => y.Stats)
                    .Include(x => x.LeagueOfLegendsGameParticipants).ThenInclude(y => y.Challenges)
                    .Include(x => x.LeagueOfLegendsGameParticipants).ThenInclude(y => y.RankChange)
                    .Where(x => x.LeagueOfLegendsGameParticipants.Any(y => y.PlayerId == request.PlayerId));

                // Riot writes the position in upper case (TOP, JUNGLE, ...), so the caller's value is
                // normalized rather than trusted as-is. Games Riot could not assign a role to keep an
                // empty TeamPosition and are therefore excluded by this filter, as intended. The clause
                // is applied to the same query the count and the page are built from, so pagination
                // stays consistent with the filtered set.
                var teamPosition = NormalizeTeamPosition(request.TeamPosition);

                if (teamPosition is not null)
                {
                    query = query.Where(x => x.LeagueOfLegendsGameParticipants.Any(y => y.PlayerId == request.PlayerId && y.TeamPosition == teamPosition));
                }

                if (request.RankedGamesOnly == true)
                {
                    query = query.Where(x => x.LeagueOfLegendsGameParticipants.Any(y => y.PlayerId == request.PlayerId) && x.Queue != null && x.Queue.Description != null && x.Queue.Description.Contains("Rank"));
                }

                if (request.QueueIds is { Count: > 0 })
                {
                    query = query.Where(x => x.QueueId.HasValue && request.QueueIds.Contains(x.QueueId.Value));
                }

                if (request.StartDate.HasValue)
                {
                    query = query.Where(x => x.GameStart >= request.StartDate.Value);
                }

                if (request.EndDate.HasValue)
                {
                    query = query.Where(x => x.GameStart <= request.EndDate.Value);
                }

                var count = await query.CountAsync(cancellationToken);
                var resultsFromDb = await query.OrderByDescending(x => x.GameStart)
                    .Skip((page - 1) * size)
                    .Take(size)
                    .ToListAsync(cancellationToken);

                return new ListResultDto<LoLGame>
                {
                    Page = page,
                    Results = resultsFromDb,
                    ResultsPerPage = size,
                    Total = count,
                };
            }
        }

        /// <summary>
        /// Normalizes a caller-supplied team position to the upper-case form Riot stores.
        /// Duplicated from <see cref="Summoners.Queries.GetLeaguePlayerById.GetLeaguePlayerByIdQueryHandler"/>:
        /// worth factoring out into a shared helper if a third caller shows up.
        /// </summary>
        /// <param name="teamPosition">Raw team position coming from the query.</param>
        /// <returns>Normalized team position, or null when no filter was asked for.</returns>
        private static string? NormalizeTeamPosition(string? teamPosition)
        {
            return string.IsNullOrWhiteSpace(teamPosition) ? null : teamPosition.Trim().ToUpperInvariant();
        }
    }
}
