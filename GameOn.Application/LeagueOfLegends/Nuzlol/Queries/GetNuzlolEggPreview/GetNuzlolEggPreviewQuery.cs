// <copyright file="GetNuzlolEggPreviewQuery.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolEggPreview
{
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using MediatR;

    /// <summary>
    /// What an egg from the parents chosen so far could hatch in a run. Readable by anyone, like the run; changes nothing.
    /// </summary>
    public class GetNuzlolEggPreviewQuery : IRequest<NuzlolEggPreviewDto>
    {
        /// <summary>
        /// Gets or sets the run ID.
        /// </summary>
        public int RunId { get; set; }

        /// <summary>
        /// Gets or sets the UIDs of the parents chosen: one or two.
        /// </summary>
        public List<string> Parents { get; set; } = new List<string>();
    }
}
