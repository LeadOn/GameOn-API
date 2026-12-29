// <copyright file="ReportClientProfileCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Summoners.Commands.ReportClientProfile
{
    using GameOn.Application.Common.Players.Queries.GetConnectedPlayer;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// ReportClientProfileCommandHandler class.
    /// </summary>
    /// <remarks>
    /// The report is the player's word, like the skins and the rank readings: it is only accepted for the
    /// sender's own accounts (their main or a smurf linked to it), found by Riot ID.
    /// </remarks>
    public class ReportClientProfileCommandHandler : IRequestHandler<ReportClientProfileCommand, ReportClientProfileResult>
    {
        private readonly IApplicationDbContext context;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="ReportClientProfileCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="mediator">Mediator, injected.</param>
        public ReportClientProfileCommandHandler(IApplicationDbContext context, ISender mediator)
        {
            this.context = context;
            this.mediator = mediator;
        }

        /// <inheritdoc />
        public async Task<ReportClientProfileResult> Handle(ReportClientProfileCommand request, CancellationToken cancellationToken)
        {
            var report = request.Report;
            var problem = LoLClientProfilePolicy.Problem(report);
            if (problem is not null)
            {
                return new ReportClientProfileResult { Status = ReportClientProfileStatus.Invalid, Message = problem };
            }

            var me = await this.mediator.Send(new GetConnectedPlayerQuery { ConnectedPlayer = request.ConnectedPlayer }, cancellationToken);
            if (me is null)
            {
                return new ReportClientProfileResult { Status = ReportClientProfileStatus.PlayerNotFound, Message = "Player not found." };
            }

            var found = await LoLClientAccountResolver.Resolve(this.context, me.Id, report.Puuid, report.RiotId, cancellationToken);
            if (found is null)
            {
                return new ReportClientProfileResult { Status = ReportClientProfileStatus.NotYourAccount, Message = "This client account is not one of yours." };
            }

            var account = await this.context.Players.FirstAsync(x => x.Id == found.Id, cancellationToken);
            var now = DateTime.UtcNow;

            if (report.Honor is { } honor)
            {
                account.LolHonorLevel = honor.Level;
                account.LolHonorCheckpoint = honor.Checkpoint is >= 0 ? honor.Checkpoint : null;
                account.LolHonorReadOn = now;
            }

            // A split the catalogue lacks (a new one since the migration) is added from what the client says.
            // Saved on its own so two clients reporting the same new split at once do not fail with a PK violation.
            var seasons = await this.context.LeagueOfLegendsSeasons.ToListAsync(cancellationToken);
            if (report.Season is { } season && seasons.All(x => x.Id != season.Id))
            {
                var added = LoLSeasonCatalog.FromClient(season, seasons);
                this.context.LeagueOfLegendsSeasons.Add(added);

                try
                {
                    await this.context.SaveChangesAsync(cancellationToken);
                    seasons.Add(added);
                    await this.ReassignSnapshotsFrom(added.StartsOn, seasons, cancellationToken);
                }
                catch (DbUpdateException)
                {
                    // Another concurrent client report just inserted this season ID: detach ours and reload.
                    this.context.LeagueOfLegendsSeasons.Remove(added);
                    seasons = await this.context.LeagueOfLegendsSeasons.AsNoTracking().ToListAsync(cancellationToken);
                }
            }

            var rows = await this.context.LeagueOfLegendsRankedSeasons
                .Where(x => x.PlayerId == account.Id)
                .ToListAsync(cancellationToken);
            var (newRows, changed) = LoLRankedSeasonMerger.Apply(rows, account.Id, report, seasons.Select(x => x.Id).ToHashSet(), now);
            this.context.LeagueOfLegendsRankedSeasons.AddRange(newRows);

            await this.context.SaveChangesAsync(cancellationToken);

            return new ReportClientProfileResult
            {
                Status = ReportClientProfileStatus.Recorded,
                Result = new LoLClientProfileResultDto { PlayerId = account.Id, SeasonsWritten = changed },
            };
        }

        private async Task ReassignSnapshotsFrom(DateTime startsOn, List<GameOn.Domain.LoLSeason> seasons, CancellationToken cancellationToken)
        {
            var affected = await this.context.LeagueOfLegendsRankHistory
                .Where(x => x.CreatedOn >= startsOn)
                .ToListAsync(cancellationToken);

            foreach (var snapshot in affected)
            {
                var resolved = LoLSeasonResolver.ResolveSeason(seasons, snapshot.CreatedOn)?.Id;
                if (resolved != snapshot.SeasonId)
                {
                    snapshot.SeasonId = resolved;
                }
            }
        }
    }
}
