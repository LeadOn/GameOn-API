// <copyright file="ImportOpggSeasonsCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Commands.ImportOpggSeasons
{
    using GameOn.Application.Common.Players;
    using GameOn.Application.LeagueOfLegends.Ranked.Services;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using GameOn.External.OpGg.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// ImportOpggSeasonsCommandHandler class.
    /// </summary>
    public class ImportOpggSeasonsCommandHandler : IRequestHandler<ImportOpggSeasonsCommand, ImportLoLOpggSeasonsResultDto>
    {
        private static readonly TimeSpan BetweenPlayersDelay = TimeSpan.FromMilliseconds(300);

        private readonly IApplicationDbContext context;
        private readonly IOpggSummonerService opgg;
        private readonly IServiceScopeFactory scopes;
        private readonly ILogger<ImportOpggSeasonsCommandHandler> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ImportOpggSeasonsCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="opgg">OP.GG summoner client, injected.</param>
        /// <param name="scopes">Scope factory, injected: one scope per player so one failure never poisons the next.</param>
        /// <param name="logger">Logger, injected.</param>
        public ImportOpggSeasonsCommandHandler(
            IApplicationDbContext context,
            IOpggSummonerService opgg,
            IServiceScopeFactory scopes,
            ILogger<ImportOpggSeasonsCommandHandler> logger)
        {
            this.context = context;
            this.opgg = opgg;
            this.scopes = scopes;
            this.logger = logger;
        }

        /// <inheritdoc />
        public async Task<ImportLoLOpggSeasonsResultDto> Handle(ImportOpggSeasonsCommand request, CancellationToken cancellationToken)
        {
            var result = new ImportLoLOpggSeasonsResultDto();

            var playersQuery = this.context.Players.AsNoTracking().AsQueryable();
            if (request.PlayerId is int targetId)
            {
                playersQuery = playersQuery.Where(x => x.Id == targetId);
            }
            else
            {
                playersQuery = playersQuery.Where(x => !x.Archived && x.RiotGamesPUUID != null && x.RiotGamesPUUID != string.Empty);
                if (!request.IncludeOutOfCrew)
                {
                    playersQuery = playersQuery.InCrewOnly();
                }
            }

            var players = await playersQuery
                .OrderBy(x => x.Id)
                .Select(x => new { x.Id, x.RiotGamesNickname, x.RiotGamesTagLine })
                .ToListAsync(cancellationToken);

            var seasons = await this.context.LeagueOfLegendsSeasons
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            for (var i = 0; i < players.Count; i++)
            {
                var player = players[i];
                result.PlayersScanned++;

                var entry = new ImportLoLOpggPlayerResultDto
                {
                    PlayerId = player.Id,
                    RiotId = string.IsNullOrWhiteSpace(player.RiotGamesNickname) || string.IsNullOrWhiteSpace(player.RiotGamesTagLine)
                        ? null
                        : $"{player.RiotGamesNickname}#{player.RiotGamesTagLine}",
                };

                try
                {
                    using var scope = this.scopes.CreateScope();
                    var scopedContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

                    if (request.BackfillRankHistorySeasons)
                    {
                        var filled = await BackfillPlayerRankHistorySeasons(scopedContext, player.Id, seasons, cancellationToken);
                        entry.RankHistorySeasonIdsFilled = filled;
                        result.RankHistorySeasonIdsFilled += filled;
                    }

                    if (string.IsNullOrWhiteSpace(player.RiotGamesNickname) || string.IsNullOrWhiteSpace(player.RiotGamesTagLine))
                    {
                        entry.Status = "skipped_no_riot_id";
                        result.Players.Add(entry);
                        continue;
                    }

                    var profile = await this.opgg.GetSummonerProfile(player.RiotGamesNickname, player.RiotGamesTagLine, cancellationToken);
                    if (profile is null)
                    {
                        entry.Status = "not_found";
                        result.Players.Add(entry);
                        continue;
                    }

                    result.PlayersFound++;
                    var main = profile.MostChampions.FirstOrDefault();
                    entry.MainChampionName = main?.ChampionName;
                    entry.MainChampionGames = main?.Games;
                    entry.LadderRank = profile.LadderRank;
                    entry.LadderTotal = profile.LadderTotal;

                    var existingRows = await scopedContext.LeagueOfLegendsRankedSeasons
                        .Where(x => x.PlayerId == player.Id)
                        .ToListAsync(cancellationToken);

                    var snapshotSplits = (await scopedContext.LeagueOfLegendsRankHistory
                            .AsNoTracking()
                            .Where(x => x.PlayerId == player.Id && (x.QueueType == LoLRankOrder.SoloQueue || x.QueueType == LoLRankOrder.FlexQueue))
                            .Select(x => new { x.QueueType, x.SeasonId, x.CreatedOn })
                            .ToListAsync(cancellationToken))
                        .Select(x => (x.QueueType, SeasonId: x.SeasonId ?? LoLSeasonResolver.ResolveSeason(seasons, x.CreatedOn)?.Id))
                        .Where(x => x.SeasonId is not null)
                        .Select(x => (x.QueueType, x.SeasonId!.Value))
                        .ToHashSet();

                    var (added, changed) = LoLOpggSeasonMapper.Apply(
                        existingRows,
                        player.Id,
                        profile,
                        seasons,
                        snapshotSplits,
                        request.OverwriteSnapshots,
                        DateTime.UtcNow);

                    if (added.Count > 0)
                    {
                        scopedContext.LeagueOfLegendsRankedSeasons.AddRange(added);
                    }

                    if (changed > 0)
                    {
                        await scopedContext.SaveChangesAsync(cancellationToken);
                    }

                    entry.SeasonsWritten = changed;
                    entry.Status = changed > 0 ? "imported" : "up_to_date";
                    result.SeasonsWritten += changed;
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    this.logger.LogWarning(ex, "OP.GG season import failed for player {PlayerId} ({RiotId}).", player.Id, entry.RiotId);
                    entry.Status = "failed";
                    entry.Error = ex.Message;
                }

                result.Players.Add(entry);

                if (i + 1 < players.Count)
                {
                    await Task.Delay(BetweenPlayersDelay, cancellationToken);
                }
            }

            return result;
        }

        private static async Task<int> BackfillPlayerRankHistorySeasons(
            IApplicationDbContext scopedContext,
            int playerId,
            IReadOnlyList<LoLSeason> seasons,
            CancellationToken cancellationToken)
        {
            var missing = await scopedContext.LeagueOfLegendsRankHistory
                .Where(x => x.PlayerId == playerId && x.SeasonId == null)
                .ToListAsync(cancellationToken);

            var filled = 0;
            foreach (var snapshot in missing)
            {
                var resolved = LoLSeasonResolver.ResolveSeason(seasons, snapshot.CreatedOn)?.Id;
                if (resolved is not null)
                {
                    snapshot.SeasonId = resolved;
                    filled++;
                }
            }

            if (filled > 0)
            {
                await scopedContext.SaveChangesAsync(cancellationToken);
            }

            return filled;
        }
    }
}
