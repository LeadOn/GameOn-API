// <copyright file="RefreshApexCutoffsCommand.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Ranked.Commands.RefreshApexCutoffs
{
    using MediatR;

    /// <summary>
    /// RefreshApexCutoffsCommand class. Reads today's Grandmaster and Challenger leagues of both ranked queues
    /// from league-v4 and keeps how many players each holds and the fewest LP among them.
    /// </summary>
    public class RefreshApexCutoffsCommand : IRequest<int>
    {
    }
}
