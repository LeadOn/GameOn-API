// <copyright file="ProcessValorantBackgroundQueueJob.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Services.Jobs
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using GameOn.Application.Valorant.Background.Commands.BackfillValorantPlayerHistory;
    using GameOn.Application.Valorant.Background.Commands.RefreshValorantPlayerExtras;
    using GameOn.Application.Valorant.Background.Commands.ReimportValorantMatches;
    using GameOn.Common.DTOs.Valorant;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Single consumer of <see cref="IValorantBackgroundQueue"/>: runs the backfills, reimports and daily
    /// extras one at a time. Every HenrikDev call they make is low priority, so the regular refresh and the
    /// players' clicks always keep a share of the quota.
    /// </summary>
    /// <param name="queue">Queue of the Valorant background tasks.</param>
    /// <param name="serviceScopeFactory">Factory creating a dependency injection scope for each run.</param>
    /// <param name="logger">Logger.</param>
    public class ProcessValorantBackgroundQueueJob(IValorantBackgroundQueue queue, IServiceScopeFactory serviceScopeFactory, ILogger<ProcessValorantBackgroundQueueJob> logger) : BackgroundService
    {
        /// <inheritdoc/>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("ProcessValorantBackgroundQueueJob started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                var task = await queue.DequeueAsync(stoppingToken);
                logger.LogInformation("Valorant background task {Kind} started (player {PlayerId}).", task.Kind, task.PlayerId);

                // An exception escaping ExecuteAsync ends this job for good: a task that fails is recorded as
                // failed and the line moves on. The filter tests the token, not the exception type: an HttpClient
                // timeout is an OperationCanceledException too, and only a shutdown must get through.
                try
                {
                    using var scope = serviceScopeFactory.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                    IRequest<string> command = task.Kind switch
                    {
                        ValBackgroundTaskKind.Backfill => new BackfillValorantPlayerHistoryCommand { PlayerId = task.PlayerId ?? 0 },
                        ValBackgroundTaskKind.Reimport => new ReimportValorantMatchesCommand { PlayerId = task.PlayerId, Since = task.Since },
                        _ => new RefreshValorantPlayerExtrasCommand { PlayerId = task.PlayerId ?? 0 },
                    };

                    var summary = await mediator.Send(command, stoppingToken);
                    queue.Complete(summary, failed: false);
                    logger.LogInformation("Valorant background task {Kind} done: {Summary}", task.Kind, summary);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    queue.Complete(ex.Message, failed: true);
                    logger.LogError(ex, "Valorant background task {Kind} failed (player {PlayerId}).", task.Kind, task.PlayerId);
                }
            }
        }
    }
}
