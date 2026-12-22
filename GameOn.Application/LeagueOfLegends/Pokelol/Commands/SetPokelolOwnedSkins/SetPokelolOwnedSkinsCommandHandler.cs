// <copyright file="SetPokelolOwnedSkinsCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Commands.SetPokelolOwnedSkins
{
    using System.Globalization;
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
    public class SetPokelolOwnedSkinsCommandHandler : IRequestHandler<SetPokelolOwnedSkinsCommand, PokelolMeDto?>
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
        public async Task<PokelolMeDto?> Handle(SetPokelolOwnedSkinsCommand request, CancellationToken cancellationToken)
        {
            var player = await PokelolPlayers.Require(this.mediator, request.ConnectedPlayer, cancellationToken);
            var skins = request.Request.Skins ?? new Dictionary<string, List<int>>();
            if (skins.Count > MaxChampions || skins.Values.Any(x => x is null || x.Count > MaxSkinsPerChampion)
                || request.Request.Champions?.Count > MaxChampions)
            {
                throw new PokelolEngineException("Liste de skins illisible.");
            }

            // Champion keys only, as Data Dragon writes them ("103"), for the champions and the skins alike: anything
            // else is dropped.
            var champions = request.Request.Champions?
                .Where(IsChampionKey)
                .Distinct()
                .OrderBy(int.Parse)
                .ToList();

            var clean = skins
                .Where(x => IsChampionKey(x.Key))
                .OrderBy(x => int.Parse(x.Key))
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
                throw new PokelolEngineException("Le client LoL est connecté sur un compte qui n'est ni le tien ni un de tes smurfs : ses skins ne sont pas enregistrés.", 409, PokelolErrorCodes.WrongAccount);
            }

            var skinsJson = PokelolJson.Write(clean);
            var championsJson = champions is null ? null : PokelolJson.Write(champions);
            var now = DateTime.UtcNow;
            var puuid = account.RiotGamesPUUID;
            void Apply(PokelolProfile profile)
            {
                // A list sent again unchanged writes nothing but the time it was read: the context only sends the
                // columns whose value changed.
                profile.OwnedSkins = skinsJson;
                if (championsJson is not null)
                {
                    profile.OwnedChampions = championsJson;
                }

                // The stored form of the PUUID, the one runs carry (`run.Account.Puuid`), never the client's.
                profile.OwnedSkinsPuuid = puuid;
                profile.OwnedSkinsUpdatedOn = now;
            }

            await this.SaveProfile(account.Id, Apply, cancellationToken);

            // This route stays open for the profile's collection: without PokeLoL, the skins are all it touches, and it
            // says nothing of the runs.
            if (PokelolAccess.Refusal(PokelolOpening.IsOpen(PokelolOpening.OpenSince(), now), player.PokelolAccess, isAdminPass: false) is not null)
            {
                return null;
            }

            // The champions waiting for their skin draw it now, in the runs played on this account only; a run is
            // written only when one is drawn.
            if (!string.IsNullOrEmpty(puuid))
            {
                var playing = await this.context.PokelolRuns
                    .AsNoTracking()
                    .Where(x => (x.PlayerId == player.Id || x.PlayerId == account.Id) && (x.Status == "starter" || x.Status == "active" || x.Status == "paused"))
                    .Select(x => x.Id)
                    .ToListAsync(cancellationToken);
                foreach (var runId in playing)
                {
                    await this.runs.DrawPendingSkins(runId, puuid, cancellationToken);
                }
            }

            // The player's page, with the skins of the account just read: the client may be signed in on a smurf,
            // whose list is not the main's the page shows otherwise.
            var me = await this.mediator.Send(new GetPokelolMeQuery { ConnectedPlayer = request.ConnectedPlayer, IsAdmin = request.IsAdmin }, cancellationToken);
            me.OwnedSkins = clean.Values.Sum(x => x.Count);
            me.OwnedSkinsUpdatedOn = now;
            return me;
        }

        private static bool IsChampionKey(string? value)
            => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var key) && key > 0 && key.ToString(CultureInfo.InvariantCulture) == value;

        private async Task SaveProfile(int accountId, Action<PokelolProfile> apply, CancellationToken cancellationToken)
        {
            var profile = await this.context.PokelolProfiles.FirstOrDefaultAsync(x => x.PlayerId == accountId, cancellationToken);
            var created = profile is null;
            if (profile is null)
            {
                profile = new PokelolProfile { PlayerId = accountId };
                this.context.PokelolProfiles.Add(profile);
            }

            apply(profile);
            try
            {
                await this.context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException) when (created)
            {
                // Another request created the profile meanwhile (a run created at the same time): the insert that lost
                // is dropped and the list written over the one that won. Anything else rethrows.
                this.context.PokelolProfiles.Remove(profile);
                var existing = await this.context.PokelolProfiles.FirstOrDefaultAsync(x => x.PlayerId == accountId, cancellationToken);
                if (existing is null)
                {
                    throw;
                }

                apply(existing);
                await this.context.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
