// <copyright file="SyncActivePokelolRunsCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.SyncActivePokelolRuns
{
    using MediatR;

    /// <summary>
    /// Synchronises every run being played, refreshing from Riot the accounts not refreshed for a while.
    /// Sent by the background job.
    /// </summary>
    public class SyncActivePokelolRunsCommand : IRequest<int>
    {
        /// <summary>
        /// Gets or sets how long an account goes without a Riot refresh before the job asks for one.
        /// </summary>
        public TimeSpan RefreshAfter { get; set; } = TimeSpan.FromMinutes(6);
    }
}
