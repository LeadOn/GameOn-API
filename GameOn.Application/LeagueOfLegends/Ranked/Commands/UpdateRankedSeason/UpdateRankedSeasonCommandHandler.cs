// <copyright file="UpdateRankedSeasonCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Commands.UpdateRankedSeason
{
    using GameOn.Application.LeagueOfLegends.Summoners.Queries.GetSummonerSeasons;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// UpdateRankedSeasonCommandHandler class.
    /// </summary>
    public class UpdateRankedSeasonCommandHandler : IRequestHandler<UpdateRankedSeasonCommand, UpdateRankedSeasonResult>
    {
        private readonly IApplicationDbContext context;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="UpdateRankedSeasonCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="mediator">Mediator, injected.</param>
        public UpdateRankedSeasonCommandHandler(IApplicationDbContext context, ISender mediator)
        {
            this.context = context;
            this.mediator = mediator;
        }

        /// <inheritdoc />
        public async Task<UpdateRankedSeasonResult> Handle(UpdateRankedSeasonCommand request, CancellationToken cancellationToken)
        {
            var update = request.Update;
            if (!LoLRankOrder.RankedQueues.Contains(update.QueueType))
            {
                return Invalid("Unknown ranked queue.");
            }

            var end = Read(update.EndTier, update.EndDivision, update.EndLp, out var endProblem);
            var peak = Read(update.HighestTier, update.HighestDivision, update.HighestLp, out var peakProblem);
            if ((endProblem ?? peakProblem) is not null)
            {
                return Invalid(endProblem ?? peakProblem!);
            }

            if (!await this.context.Players.AnyAsync(x => x.Id == update.PlayerId, cancellationToken)
                || !await this.context.LeagueOfLegendsSeasons.AnyAsync(x => x.Id == update.SeasonId, cancellationToken))
            {
                return new UpdateRankedSeasonResult { Status = UpdateRankedSeasonStatus.NotFound, Message = "Unknown account or season." };
            }

            var row = await this.context.LeagueOfLegendsRankedSeasons
                .FirstOrDefaultAsync(x => x.PlayerId == update.PlayerId && x.QueueType == update.QueueType && x.SeasonId == update.SeasonId, cancellationToken);

            if (end is null && peak is null)
            {
                // Nothing left: the row goes, and the season falls back on the readings.
                if (row is not null)
                {
                    this.context.LeagueOfLegendsRankedSeasons.Remove(row);
                }
            }
            else
            {
                if (row is null)
                {
                    row = new LoLRankedSeason { PlayerId = update.PlayerId, QueueType = update.QueueType, SeasonId = update.SeasonId };
                    this.context.LeagueOfLegendsRankedSeasons.Add(row);
                }

                row.EndTier = end?.Tier;
                row.EndDivision = end?.Division;
                row.EndLp = end?.Lp;
                row.HighestTier = peak?.Tier;
                row.HighestDivision = peak?.Division;
                row.HighestLp = peak?.Lp;
                row.Source = LoLRankedSeason.AdminSource;
                row.ReadOn = DateTime.UtcNow;
            }

            await this.context.SaveChangesAsync(cancellationToken);

            return new UpdateRankedSeasonResult
            {
                Status = UpdateRankedSeasonStatus.Updated,
                Seasons = await this.mediator.Send(new GetSummonerSeasonsQuery { PlayerId = update.PlayerId }, cancellationToken),
            };
        }

        private static UpdateRankedSeasonResult Invalid(string message)
            => new UpdateRankedSeasonResult { Status = UpdateRankedSeasonStatus.Invalid, Message = message };

        // A side without a tier is empty; with one, its division must be readable below Master.
        private static (string Tier, string Division, int? Lp)? Read(string? rawTier, string? rawDivision, int? lp, out string? problem)
        {
            problem = null;
            if (string.IsNullOrWhiteSpace(rawTier))
            {
                return null;
            }

            var tier = LoLRankOrder.Tier(rawTier);
            if (tier is null)
            {
                problem = "Unknown tier.";
                return null;
            }

            var division = LoLRankOrder.Division(tier, rawDivision);
            if (division is null)
            {
                problem = "Unknown division.";
                return null;
            }

            if (lp is < 0 or > 10000)
            {
                problem = "Impossible LP.";
                return null;
            }

            return (tier, division, lp);
        }
    }
}
