// <copyright file="GetSummonerSeasonsQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Queries.GetSummonerSeasons
{
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetSummonerSeasonsQueryHandler class.
    /// </summary>
    public class GetSummonerSeasonsQueryHandler : IRequestHandler<GetSummonerSeasonsQuery, LoLRankedSeasonsDto?>
    {
        private const int SoloQueueId = 420;
        private const int FlexQueueId = 440;

        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetSummonerSeasonsQueryHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public GetSummonerSeasonsQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc />
        public async Task<LoLRankedSeasonsDto?> Handle(GetSummonerSeasonsQuery request, CancellationToken cancellationToken)
        {
            if (!await this.context.Players.AnyAsync(x => x.Id == request.PlayerId, cancellationToken))
            {
                return null;
            }

            var seasons = await this.context.LeagueOfLegendsSeasons.AsNoTracking().ToListAsync(cancellationToken);
            var rows = await this.context.LeagueOfLegendsRankedSeasons
                .AsNoTracking()
                .Where(x => x.PlayerId == request.PlayerId)
                .ToListAsync(cancellationToken);
            var snapshots = await this.context.LeagueOfLegendsRankHistory
                .AsNoTracking()
                .Where(x => x.PlayerId == request.PlayerId && (x.QueueType == LoLRankOrder.SoloQueue || x.QueueType == LoLRankOrder.FlexQueue))
                .Select(x => new LoLRankSnapshot(x.QueueType, x.Tier, x.Rank, x.LeaguePoints, x.CreatedOn, x.SeasonId, x.Wins, x.Losses))
                .ToListAsync(cancellationToken);
            var games = (await this.context.LeagueOfLegendsGameParticipants
                    .AsNoTracking()
                    .Where(x => x.PlayerId == request.PlayerId
                        && x.ChampionName != string.Empty
                        && !x.Game.IsRemake
                        && (x.Game.QueueId == SoloQueueId || x.Game.QueueId == FlexQueueId))
                    .Select(x => new { x.Game.QueueId, x.ChampionId, x.ChampionName, x.Win, x.Game.GameStart })
                    .ToListAsync(cancellationToken))
                .Select(x => new LoLRankedGameEntry(
                    x.QueueId == SoloQueueId ? LoLRankOrder.SoloQueue : LoLRankOrder.FlexQueue,
                    x.ChampionId,
                    x.ChampionName,
                    x.Win,
                    x.GameStart))
                .ToList();

            return LoLSeasonSummaryBuilder.Build(seasons, rows, snapshots, DateTime.UtcNow, games);
        }
    }
}
