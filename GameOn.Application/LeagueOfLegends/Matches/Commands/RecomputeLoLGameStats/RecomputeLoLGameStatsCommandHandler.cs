// <copyright file="RecomputeLoLGameStatsCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Commands.RecomputeLoLGameStats
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using GameOn.Common.DTOs.LeagueOfLegends;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// <see cref="RecomputeLoLGameStatsCommand"/> handler. Each match runs in its own DI scope so the
    /// DbContext never tracks more than one match, and only the two timeline frames needed for scoring
    /// (14-minute lane snapshot and end-of-game snapshot) plus ward/objective events are loaded.
    /// </summary>
    public class RecomputeLoLGameStatsCommandHandler : IRequestHandler<RecomputeLoLGameStatsCommand, RecomputeLoLGameStatsResultDto>
    {
        private const int MinLaneComparisonSeconds = 8 * 60;
        private const int TargetLaneMinuteMs = 14 * 60 * 1000;
        private const int LaneFrameToleranceMs = 90 * 1000;

        private static readonly string[] RelevantEventTypes =
        {
            "WARD_PLACED",
            "WARD_KILL",
            "BUILDING_KILL",
            "ELITE_MONSTER_KILL",
        };

        private readonly IApplicationDbContext context;
        private readonly IServiceScopeFactory scopeFactory;

        /// <summary>
        /// Initializes a new instance of the <see cref="RecomputeLoLGameStatsCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="scopeFactory">Scope factory, injected.</param>
        public RecomputeLoLGameStatsCommandHandler(IApplicationDbContext context, IServiceScopeFactory scopeFactory)
        {
            this.context = context;
            this.scopeFactory = scopeFactory;
        }

        /// <inheritdoc />
        public async Task<RecomputeLoLGameStatsResultDto> Handle(RecomputeLoLGameStatsCommand request, CancellationToken cancellationToken)
        {
            var query = this.context.LeagueOfLegendsGames.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.MatchId))
            {
                var targetMatchId = request.MatchId.Trim();
                query = query.Where(x => x.MatchId == targetMatchId);
            }

            if (request.Since is { } since)
            {
                query = query.Where(x => x.GameStart >= since);
            }

            if (request.PlayerId is { } playerId)
            {
                query = query.Where(x => x.LeagueOfLegendsGameParticipants.Any(p => p.PlayerId == playerId));
            }

            var matchIds = await query
                .OrderBy(x => x.GameStart)
                .Select(x => x.MatchId)
                .ToListAsync(cancellationToken);

            var result = new RecomputeLoLGameStatsResultDto();

            foreach (var matchId in matchIds)
            {
                using var scope = this.scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

                var game = await db.LeagueOfLegendsGames
                    .Include(x => x.Queue)
                    .FirstOrDefaultAsync(x => x.MatchId == matchId, cancellationToken);

                if (game is null)
                {
                    continue;
                }

                var participants = await db.LeagueOfLegendsGameParticipants
                    .Include(x => x.Stats)
                    .Include(x => x.Challenges)
                    .Where(x => x.MatchId == matchId)
                    .ToListAsync(cancellationToken);

                if (participants.Count == 0)
                {
                    continue;
                }

                var frames = await LoadScoringFramesAsync(db, matchId, cancellationToken);
                var fallbackDurationMs = game.GameEnd > game.GameStart
                    ? (int)Math.Min(int.MaxValue, (game.GameEnd - game.GameStart).TotalMilliseconds)
                    : (int?)null;

                LoLGameParticipantStatCalculator.ComputeAll(
                    participants,
                    frames,
                    game.Queue?.Map,
                    fallbackDurationMs: fallbackDurationMs);

                var (mvpParticipantId, aceParticipantId) = LoLGameParticipantStatCalculator.DetermineMvpAndAce(
                    participants,
                    game.WinningTeamId,
                    game.IsRemake);

                if (game.MvpParticipantId != mvpParticipantId)
                {
                    result.MvpChanged++;
                }

                if (game.AceParticipantId != aceParticipantId)
                {
                    result.AceChanged++;
                }

                game.MvpParticipantId = mvpParticipantId;
                game.AceParticipantId = aceParticipantId;

                await db.SaveChangesAsync(cancellationToken);

                result.MatchesRecomputed++;
                result.ParticipantsUpdated += participants.Count;
            }

            return result;
        }

        private static async Task<List<LoLGameTimelineFrame>> LoadScoringFramesAsync(
            IApplicationDbContext db,
            string matchId,
            CancellationToken cancellationToken)
        {
            var frameMeta = await db.LeagueOfLegendsGameTimelineFrames
                .AsNoTracking()
                .Where(f => f.MatchId == matchId)
                .Select(f => new
                {
                    f.Id,
                    f.Timestamp,
                    HasParticipants = f.LoLGameTimelineFrameParticipants.Any(),
                })
                .ToListAsync(cancellationToken);

            if (frameMeta.Count == 0)
            {
                return new List<LoLGameTimelineFrame>();
            }

            var lastTimestamp = frameMeta.Max(f => f.Timestamp);
            var durationSeconds = lastTimestamp / 1000;

            var lastFrame = frameMeta
                .Where(f => f.Timestamp == lastTimestamp)
                .OrderByDescending(f => f.HasParticipants)
                .First();

            var selectedIds = new HashSet<int> { lastFrame.Id };

            if (durationSeconds >= MinLaneComparisonSeconds)
            {
                var targetLaneMs = (int)Math.Min(TargetLaneMinuteMs, durationSeconds * 1000.0 * 0.80);
                var laneFrame = frameMeta
                    .Where(f => f.HasParticipants)
                    .MinBy(f => Math.Abs(f.Timestamp - targetLaneMs));

                if (laneFrame is not null && Math.Abs(laneFrame.Timestamp - targetLaneMs) <= LaneFrameToleranceMs)
                {
                    selectedIds.Add(laneFrame.Id);
                }
            }

            var frameParticipants = await db.LeagueOfLegendsGameTimelineFrameParticipants
                .AsNoTracking()
                .Where(fp => selectedIds.Contains(fp.LoLGameTimelineFrameId))
                .ToListAsync(cancellationToken);

            var participantsByFrameId = frameParticipants
                .GroupBy(fp => fp.LoLGameTimelineFrameId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var relevantEvents = await db.LeagueOfLegendsGameTimelineEvents
                .AsNoTracking()
                .Include(e => e.LoLGameTimelineEventAssists)
                .Where(e => e.MatchId == matchId && RelevantEventTypes.Contains(e.EventType))
                .ToListAsync(cancellationToken);

            var frames = new List<LoLGameTimelineFrame>(selectedIds.Count);

            foreach (var meta in frameMeta.Where(m => selectedIds.Contains(m.Id)).OrderBy(m => m.Timestamp))
            {
                frames.Add(new LoLGameTimelineFrame
                {
                    Id = meta.Id,
                    MatchId = matchId,
                    Timestamp = meta.Timestamp,
                    LoLGameTimelineFrameParticipants = participantsByFrameId.GetValueOrDefault(meta.Id) ?? new List<LoLGameTimelineFrameParticipant>(),
                    LoLGameTimelineEvents = meta.Id == lastFrame.Id ? relevantEvents : new List<LoLGameTimelineEvent>(),
                });
            }

            return frames;
        }
    }
}
