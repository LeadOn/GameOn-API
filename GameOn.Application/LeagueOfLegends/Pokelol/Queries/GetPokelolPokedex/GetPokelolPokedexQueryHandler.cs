// <copyright file="GetPokelolPokedexQueryHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolPokedex
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// GetPokelolPokedexQueryHandler class.
    /// </summary>
    public class GetPokelolPokedexQueryHandler : IRequestHandler<GetPokelolPokedexQuery, PokelolPokedexDto?>
    {
        private readonly IApplicationDbContext context;

        /// <summary>
        /// Initializes a new instance of the <see cref="GetPokelolPokedexQueryHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        public GetPokelolPokedexQueryHandler(IApplicationDbContext context)
        {
            this.context = context;
        }

        /// <summary>
        /// Gathers what a player did with each champion. Nothing is stored: the runs say it all, those of former rules included.
        /// </summary>
        /// <param name="runs">The player's runs.</param>
        /// <returns>The champions they had.</returns>
        public static List<PokelolPokedexEntryDto> Gather(IEnumerable<PokelolRunState> runs) => runs
            .OrderByDescending(run => run.Number)
            .SelectMany(run => run.Champions.Select(c => (Run: run, Champion: c)))
            .GroupBy(x => x.Champion.Key)
            .Select(lives => new PokelolPokedexEntryDto
            {
                Key = lives.Key,
                Captures = lives.Count(),
                Level = lives.Max(x => x.Champion.Level),
                Stage = lives.Max(x => StageOf(x.Champion)),
                Shinies = lives.Count(x => x.Champion.Shiny),
                Deaths = lives.Count(x => x.Champion.Status is "dead" or "gone"),
                Games = lives.Sum(x => x.Champion.Stats.Games),
                Wins = lives.Sum(x => x.Champion.Stats.Wins),
                Mvps = lives.Sum(x => x.Champion.Stats.Mvps ?? 0),
                Skins = lives
                    .SelectMany(x => x.Champion.EvolvedSkins
                        .Append(new PokelolSkinDto { Num = x.Champion.SkinNum, Name = x.Champion.SkinName })
                        .Select(s => new PokelolPokedexSkinDto { Num = s.Num, Name = s.Name, Shiny = x.Champion.Shiny }))
                    .Where(s => s.Num > 0)
                    .GroupBy(s => s.Num)
                    .Select(s => s.OrderByDescending(y => y.Shiny).First())
                    .OrderBy(s => s.Num)
                    .ToList(),
                Runs = lives.Select(x => LifeOf(x.Run, x.Champion)).ToList(),
            })
            .ToList();

        /// <inheritdoc/>
        public async Task<PokelolPokedexDto?> Handle(GetPokelolPokedexQuery request, CancellationToken cancellationToken)
        {
            var player = await this.context.Players.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.PlayerId && x.PokelolAccess, cancellationToken);
            if (player is null)
            {
                return null;
            }

            var runs = await this.context.PokelolRuns
                .AsNoTracking()
                .Where(x => x.PlayerId == request.PlayerId)
                .ToListAsync(cancellationToken);
            return new PokelolPokedexDto { Player = PokelolRunViews.PlayerRef(player), Champions = Gather(runs.Select(PokelolRunService.Read)) };
        }

        // Before rules version 5 an evolution was a second life, not a stage.
        private static int StageOf(PokelolChampion c) => c.PreEvolution is null ? c.EvolutionStage : Math.Max(1, c.EvolutionStage);

        private static PokelolPokedexRunDto LifeOf(PokelolRunState run, PokelolChampion c) => new PokelolPokedexRunDto
        {
            RunId = run.Id,
            Number = run.Number,
            Mode = run.Mode,
            Uid = c.Uid,
            Nickname = c.Nickname,
            How = c.ObtainedHow,
            Status = c.Status,
            Level = c.Level,
            Stage = StageOf(c),
            Shiny = c.Shiny,
            Games = c.Stats.Games,
            Wins = c.Stats.Wins,
            ObtainedOn = c.ObtainedOn,
            DiedOn = c.DiedOn,
            Epitaph = c.Epitaph,
        };
    }
}
