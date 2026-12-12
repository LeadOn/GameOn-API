// <copyright file="SetPokelolOwnedSkinsCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.SetPokelolOwnedSkins
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Queries.GetPokelolMe;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// SetPokelolOwnedSkinsCommandHandler class.
    /// </summary>
    public class SetPokelolOwnedSkinsCommandHandler : IRequestHandler<SetPokelolOwnedSkinsCommand, PokelolMeDto>
    {
        // Far above what any account owns (about 170 champions): only there to refuse a body that is not a skin list.
        private const int MaxChampions = 400;
        private const int MaxSkinsPerChampion = 120;

        private readonly IApplicationDbContext context;
        private readonly IPokelolRunService runs;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="SetPokelolOwnedSkinsCommandHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="runs">Run service.</param>
        /// <param name="mediator">Mediator.</param>
        public SetPokelolOwnedSkinsCommandHandler(IApplicationDbContext context, IPokelolRunService runs, ISender mediator)
        {
            this.context = context;
            this.runs = runs;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<PokelolMeDto> Handle(SetPokelolOwnedSkinsCommand request, CancellationToken cancellationToken)
        {
            var player = await PokelolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            var skins = request.Request.Skins ?? new Dictionary<string, List<int>>();
            if (skins.Count > MaxChampions || skins.Values.Any(x => x is null || x.Count > MaxSkinsPerChampion)
                || request.Request.Champions?.Count > MaxChampions)
            {
                throw new PokelolEngineException("Liste de skins illisible.");
            }

            // Champion keys only, as Data Dragon writes them ("103"): anything else is dropped.
            var champions = request.Request.Champions?
                .Where(x => int.TryParse(x, out var key) && key > 0 && key.ToString() == x)
                .Distinct()
                .OrderBy(int.Parse)
                .ToList();

            var clean = skins
                .Where(x => int.TryParse(x.Key, out _))
                .ToDictionary(x => x.Key, x => x.Value.Where(n => n > 0).Distinct().OrderBy(n => n).ToList());

            // Skins belong to a Riot account, and a player may sign the client in on their main or on any
            // smurf linked to it: each account keeps its own list, on its own profile. Without anything to
            // tell the account, the skins are the main's.
            var fromClient = !string.IsNullOrWhiteSpace(request.Request.Puuid) || !string.IsNullOrWhiteSpace(request.Request.RiotId);
            var account = fromClient
                ? await LoLClientAccountResolver.Resolve(this.context, player.Id, request.Request.Puuid, request.Request.RiotId, cancellationToken)
                : player;
            if (account is null)
            {
                throw new PokelolEngineException("Le client LoL est connecté sur un compte qui n'est ni le tien ni un de tes smurfs : ses skins ne sont pas enregistrés.", 409);
            }

            var profile = await this.context.PokelolProfiles.FirstOrDefaultAsync(x => x.PlayerId == account.Id, cancellationToken);
            if (profile is null)
            {
                profile = new PokelolProfile { PlayerId = account.Id };
                this.context.PokelolProfiles.Add(profile);
            }

            profile.OwnedSkins = PokelolJson.Write(clean);
            if (champions is not null)
            {
                profile.OwnedChampions = PokelolJson.Write(champions);
            }

            // The stored form of the PUUID, the one runs carry (`run.Account.Puuid`), never the client's.
            profile.OwnedSkinsPuuid = account.RiotGamesPUUID;
            profile.OwnedSkinsUpdatedOn = DateTime.UtcNow;
            await this.context.SaveChangesAsync(cancellationToken);

            // The champions waiting for their skin draw it now; the others keep theirs.
            var waiting = await this.context.PokelolRuns
                .AsNoTracking()
                .Where(x => x.PlayerId == player.Id && (x.Status == "starter" || x.Status == "active" || x.Status == "paused"))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
            foreach (var runId in waiting)
            {
                await this.runs.Act(
                    runId,
                    player.Id,
                    true,
                    (run, ctx) =>
                    {
                        PokelolEngine.ApplyOwnedSkins(run, ctx);
                        return new PokelolOutcome();
                    },
                    cancellationToken);
            }

            return await this.mediator.Send(new GetPokelolMeQuery { ConnectedPlayer = request.ConnectedPlayer }, cancellationToken);
        }
    }
}
