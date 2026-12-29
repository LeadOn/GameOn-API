// <copyright file="UpsertLoLSeasonCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Commands.UpsertLoLSeason
{
    using GameOn.Application.Common.Services;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// UpsertLoLSeasonCommandHandler class.
    /// </summary>
    public class UpsertLoLSeasonCommandHandler : IRequestHandler<UpsertLoLSeasonCommand, UpsertLoLSeasonResult>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="UpsertLoLSeasonCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        public UpsertLoLSeasonCommandHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <inheritdoc />
        public async Task<UpsertLoLSeasonResult> Handle(UpsertLoLSeasonCommand request, CancellationToken cancellationToken)
        {
            if (request.SeasonId is < 1 or > LoLClientProfilePolicy.MaxSeasonId)
            {
                return Invalid("Unknown season ID.");
            }

            if (request.Season is null)
            {
                return Invalid("Missing season.");
            }

            var startsOn = LoLSeasonResolver.ToUtc(request.Season.StartsOn);
            var endsOn = LoLSeasonResolver.ToUtc(request.Season.EndsOn);

            if (endsOn <= startsOn || startsOn.Year is < 2009 or > 2100 || endsOn.Year > 2101)
            {
                return Invalid("Impossible season dates.");
            }

            if (request.Season.Year is < 2009 or > 2100)
            {
                return Invalid("Impossible season year.");
            }

            if (request.Season.Split is < 1 or > 10)
            {
                return Invalid("Impossible split number.");
            }

            var rankedSeason = request.Season.RankedSeason?.Trim() ?? string.Empty;
            var nameProblem = TextBounds.Problem(new TextField("rankedSeason", rankedSeason, LoLSeason.RankedSeasonMaxLength, Required: true));
            if (nameProblem is not null)
            {
                return Invalid(nameProblem);
            }

            var seasons = await this.context.LeagueOfLegendsSeasons.ToListAsync(cancellationToken);
            var row = seasons.FirstOrDefault(x => x.Id == request.SeasonId);
            var affectedFrom = startsOn;

            if (row is null)
            {
                row = new LoLSeason { Id = request.SeasonId };
                this.context.LeagueOfLegendsSeasons.Add(row);
                seasons.Add(row);
            }
            else if (row.StartsOn < affectedFrom)
            {
                affectedFrom = row.StartsOn;
            }

            row.StartsOn = startsOn;
            row.EndsOn = endsOn;
            row.Year = request.Season.Year;
            row.Split = request.Season.Split;
            row.RankedSeason = rankedSeason;

            await this.context.SaveChangesAsync(cancellationToken);

            // Re-link any rank snapshot from the earliest affected timestamp onward (or already linked to this season)
            // so date adjustments or new splits immediately reflect in rank history queries.
            var snapshots = await this.context.LeagueOfLegendsRankHistory
                .Where(x => x.CreatedOn >= affectedFrom || x.SeasonId == row.Id)
                .ToListAsync(cancellationToken);

            var relinked = false;
            foreach (var snapshot in snapshots)
            {
                var resolved = LoLSeasonResolver.ResolveSeason(seasons, snapshot.CreatedOn)?.Id;
                if (resolved != snapshot.SeasonId)
                {
                    snapshot.SeasonId = resolved;
                    relinked = true;
                }
            }

            if (relinked)
            {
                await this.context.SaveChangesAsync(cancellationToken);
            }

            return new UpsertLoLSeasonResult
            {
                Status = UpsertLoLSeasonStatus.Saved,
                Season = row,
            };
        }

        private static UpsertLoLSeasonResult Invalid(string message)
            => new UpsertLoLSeasonResult { Status = UpsertLoLSeasonStatus.Invalid, Message = message };
    }
}
