// <copyright file="SetNuzlolOwnedSkinsCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Commands.SetNuzlolOwnedSkins
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Queries.GetNuzlolMe;
    using GameOn.Application.LeagueOfLegends.Nuzlol.Services;
    using GameOn.Application.LeagueOfLegends.Summoners.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// SetNuzlolOwnedSkinsCommandHandler class.
    /// </summary>
    public class SetNuzlolOwnedSkinsCommandHandler : IRequestHandler<SetNuzlolOwnedSkinsCommand, NuzlolMeDto>
    {
        // Far above what any account owns (about 170 champions): only there to refuse a body that is not a skin list.
        private const int MaxChampions = 400;
        private const int MaxSkinsPerChampion = 120;

        private readonly IApplicationDbContext context;
        private readonly INuzlolRunService runs;
        private readonly ISender mediator;

        /// <summary>
        /// Initializes a new instance of the <see cref="SetNuzlolOwnedSkinsCommandHandler"/> class.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="runs">Run service.</param>
        /// <param name="mediator">Mediator.</param>
        public SetNuzlolOwnedSkinsCommandHandler(IApplicationDbContext context, INuzlolRunService runs, ISender mediator)
        {
            this.context = context;
            this.runs = runs;
            this.mediator = mediator;
        }

        /// <inheritdoc/>
        public async Task<NuzlolMeDto> Handle(SetNuzlolOwnedSkinsCommand request, CancellationToken cancellationToken)
        {
            var player = await NuzlolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            var skins = request.Request.Skins ?? new Dictionary<string, List<int>>();
            if (skins.Count > MaxChampions || skins.Values.Any(x => x is null || x.Count > MaxSkinsPerChampion)
                || request.Request.Champions?.Count > MaxChampions)
            {
                throw new NuzlolEngineException("Liste de skins illisible.");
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
                throw new NuzlolEngineException("Le client LoL est connecté sur un compte qui n'est ni le tien ni un de tes smurfs : ses skins ne sont pas enregistrés.", 409);
            }

            var profile = await this.context.NuzlolProfiles.FirstOrDefaultAsync(x => x.PlayerId == account.Id, cancellationToken);
            if (profile is null)
            {
                profile = new NuzlolProfile { PlayerId = account.Id };
                this.context.NuzlolProfiles.Add(profile);
            }

            profile.OwnedSkins = NuzlolJson.Write(clean);
            if (champions is not null)
            {
                profile.OwnedChampions = NuzlolJson.Write(champions);
            }

            // The stored form of the PUUID, the one runs carry (`run.Account.Puuid`), never the client's.
            profile.OwnedSkinsPuuid = account.RiotGamesPUUID;
            profile.OwnedSkinsUpdatedOn = DateTime.UtcNow;
            await this.context.SaveChangesAsync(cancellationToken);

            // The champions waiting for their skin draw it now; the others keep theirs.
            var waiting = await this.context.NuzlolRuns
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
                        NuzlolEngine.ApplyOwnedSkins(run, ctx);
                        return new NuzlolOutcome();
                    },
                    cancellationToken);
            }

            return await this.mediator.Send(new GetNuzlolMeQuery { ConnectedPlayer = request.ConnectedPlayer }, cancellationToken);
        }
    }
}
