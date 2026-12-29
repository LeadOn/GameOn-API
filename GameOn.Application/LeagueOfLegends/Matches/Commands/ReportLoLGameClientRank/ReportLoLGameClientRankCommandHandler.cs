// <copyright file="ReportLoLGameClientRankCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Commands.ReportLoLGameClientRank
{
    using GameOn.Application.Common.Players.Queries.GetConnectedPlayer;
    using GameOn.Application.LeagueOfLegends.Matches.Commands.RecomputeLoLGameRankChanges;
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// ReportLoLGameClientRankCommandHandler class.
    /// </summary>
    /// <remarks>
    /// The reading is the player's word: anything sent from a browser can be forged. It is therefore only
    /// accepted for the sender's own accounts, and only ever used when it agrees with match-v5 (the game's
    /// result) and with itself (exactly one game on the counters, LP moving the way the result says), the
    /// same checks <see cref="LoLGameRankChangeCalculator"/> runs on snapshots.
    /// </remarks>
    public class ReportLoLGameClientRankCommandHandler : IRequestHandler<ReportLoLGameClientRankCommand, ReportLoLGameClientRankResult>
    {
        // league-v4's tiers, and the client's words for an account not placed yet (empty string included).
        private static readonly HashSet<string> ReadableTiers = new(StringComparer.OrdinalIgnoreCase)
        {
            string.Empty, "IRON", "BRONZE", "SILVER", "GOLD", "PLATINUM", "EMERALD", "DIAMOND", "MASTER", "GRANDMASTER", "CHALLENGER", "UNRANKED", "NONE",
        };

        // The client says "NA", "NONE" (or nothing) where there is no division.
        private static readonly HashSet<string> ReadableDivisions = new(StringComparer.OrdinalIgnoreCase)
        {
            string.Empty, "NA", "NONE", "I", "II", "III", "IV",
        };

        private readonly IApplicationDbContext context;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="ReportLoLGameClientRankCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="mediator">Mediator, injected.</param>
        public ReportLoLGameClientRankCommandHandler(IApplicationDbContext context, ISender mediator)
        {
            this.context = context;
            this.mediator = mediator;
        }

        /// <inheritdoc />
        public async Task<ReportLoLGameClientRankResult> Handle(ReportLoLGameClientRankCommand request, CancellationToken cancellationToken)
        {
            var report = request.Report;
            var invalid = Validate(request.MatchId, report);
            if (invalid is not null)
            {
                return new ReportLoLGameClientRankResult { Status = ReportLoLGameClientRankStatus.Invalid, Message = invalid };
            }

            var me = await this.mediator.Send(new GetConnectedPlayerQuery { ConnectedPlayer = request.ConnectedPlayer }, cancellationToken);
            if (me is null)
            {
                return new ReportLoLGameClientRankResult { Status = ReportLoLGameClientRankStatus.PlayerNotFound, Message = "Player not found." };
            }

            // The player's main and every smurf linked to it: a client may be signed in on any of them.
            var account = await LoLClientAccountResolver.Resolve(this.context, me.Id, report.Puuid, report.RiotId, cancellationToken);
            if (account is null || string.IsNullOrEmpty(account.RiotGamesPUUID))
            {
                return new ReportLoLGameClientRankResult { Status = ReportLoLGameClientRankStatus.NotYourAccount, Message = "This client account is not one of yours." };
            }

            // From here on, the PUUID GameOn! stores (match-v5's form), the one participations carry.
            var puuid = account.RiotGamesPUUID;

            var matchId = request.MatchId.ToUpperInvariant();
            var stored = await this.context.LeagueOfLegendsGameClientRankReports
                .FirstOrDefaultAsync(x => x.MatchId == matchId && x.Puuid == puuid, cancellationToken);
            if (stored is null)
            {
                stored = new LoLGameClientRankReport { MatchId = matchId, Puuid = puuid };
                this.context.LeagueOfLegendsGameClientRankReports.Add(stored);
            }

            stored.PlayerId = account.Id;
            stored.ReportedByPlayerId = me.Id;
            stored.QueueType = report.QueueType;
            stored.TierBefore = NormalizeTier(report.Before.Tier);
            stored.RankBefore = Division(report.Before.Division);
            stored.LeaguePointsBefore = report.Before.LeaguePoints;
            stored.WinsBefore = report.Before.Wins;
            stored.LossesBefore = report.Before.Losses;
            stored.TierAfter = NormalizeTier(report.After.Tier);
            stored.RankAfter = Division(report.After.Division);
            stored.LeaguePointsAfter = report.After.LeaguePoints;
            stored.WinsAfter = report.After.Wins;
            stored.LossesAfter = report.After.Losses;
            stored.ReportedOn = DateTime.UtcNow;
            await this.context.SaveChangesAsync(cancellationToken);

            var participation = await this.context.LeagueOfLegendsGameParticipants
                .AsNoTracking()
                .Where(x => x.MatchId == matchId && x.Puuid == puuid)
                .Select(x => new { x.Id, x.Game.GameEnd, x.Win })
                .FirstOrDefaultAsync(cancellationToken);

            // Not imported yet (match-v5 serves a game a minute or two after it ends): the import's own
            // recompute picks the report up.
            if (participation is null)
            {
                return Recorded("pending", null);
            }

            await this.mediator.Send(
                new RecomputeLoLGameRankChangesCommand { PlayerId = account.Id, Since = participation.GameEnd, Until = participation.GameEnd },
                cancellationToken);

            var change = await this.context.LeagueOfLegendsGameParticipantRankChanges
                .AsNoTracking()
                .Where(x => x.LoLGameParticipantId == participation.Id)
                .Select(x => (int?)x.LeaguePointsChange)
                .FirstOrDefaultAsync(cancellationToken);

            // Applied when the reading holds together for this game's result and the stored change is the
            // one it gives: an equal figure deduced from snapshots alone would not prove the reading used.
            var fromReport = LoLGameRankChangeCalculator.FromClientReport(stored, participation.Win);
            var used = fromReport is not null && change == fromReport.LeaguePointsChange;

            return Recorded(used ? "applied" : "incoherent", change);
        }

        private static ReportLoLGameClientRankResult Recorded(string status, int? change)
            => new ReportLoLGameClientRankResult
            {
                Status = ReportLoLGameClientRankStatus.Recorded,
                Result = new LoLClientRankReportResultDto { Status = status, LeaguePointsChange = change },
            };

        // The client says "NA", "NONE" or empty where league-v4 says "I" (Master and above, which have no division):
        // stored the league-v4 way so both sources read alike.
        private static string Division(string? division)
        {
            var trimmed = division?.Trim();
            if (string.IsNullOrEmpty(trimmed)
                || trimmed.Equals("NA", StringComparison.OrdinalIgnoreCase)
                || trimmed.Equals("NONE", StringComparison.OrdinalIgnoreCase))
            {
                return "I";
            }

            return trimmed.ToUpperInvariant();
        }

        private static string NormalizeTier(string? tier)
            => string.IsNullOrWhiteSpace(tier) ? "UNRANKED" : tier.Trim().ToUpperInvariant();

        private static string? Validate(string matchId, LoLClientRankReportRequestDto report)
        {
            if (!LoLMatchIdFormat.IsValid(matchId))
            {
                return "Malformed match ID.";
            }

            if ((string.IsNullOrWhiteSpace(report.Puuid) && string.IsNullOrWhiteSpace(report.RiotId)) || report.Puuid?.Length > 150 || report.RiotId?.Length > 100)
            {
                return "Missing account.";
            }

            if (!LoLGameRankChangeCalculator.RankedQueueTypes.Values.Contains(report.QueueType))
            {
                return "Unknown ranked queue.";
            }

            if (report.Before is null || report.After is null)
            {
                return "Missing reading.";
            }

            // Every field ends up in a bounded column: an unknown value is refused here (a 400, final for
            // the desktop app) rather than failing the save (a 500, which it would retry for hours).
            foreach (var reading in new[] { report.Before, report.After })
            {
                if (!ReadableTiers.Contains(reading.Tier?.Trim() ?? string.Empty))
                {
                    return "Unknown tier.";
                }

                if (!ReadableDivisions.Contains(reading.Division?.Trim() ?? string.Empty))
                {
                    return "Unknown division.";
                }

                if (reading.LeaguePoints is < 0 or > 10000 || reading.Wins < 0 || reading.Losses < 0)
                {
                    return "Impossible reading.";
                }
            }

            var gamesBefore = report.Before.Wins + report.Before.Losses;
            var gamesAfter = report.After.Wins + report.After.Losses;
            if (gamesAfter != gamesBefore + 1)
            {
                return "The readings must be exactly one game apart.";
            }

            return null;
        }
    }
}
