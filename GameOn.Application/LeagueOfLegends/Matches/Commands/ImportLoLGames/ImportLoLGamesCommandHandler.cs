// <copyright file="ImportLoLGamesCommandHandler.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Matches.Commands.ImportLoLGames
{
    using GameOn.Application.LeagueOfLegends.Matches.Commands.UpdateLoLGame;
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using MediatR;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// ImportLoLGamesCommandHandler class.
    /// </summary>
    public class ImportLoLGamesCommandHandler : IRequestHandler<ImportLoLGamesCommand, LoLGameImportStatus>
    {
        private readonly IApplicationDbContext context;
        private readonly IServiceScopeFactory scopes;

        /// <summary>
        /// Initializes a new instance of the <see cref="ImportLoLGamesCommandHandler"/> class.
        /// </summary>
        /// <param name="context">DbContext, injected.</param>
        /// <param name="scopes">Scope factory, injected: one scope per game imported.</param>
        public ImportLoLGamesCommandHandler(IApplicationDbContext context, IServiceScopeFactory scopes)
        {
            this.context = context;
            this.scopes = scopes;
        }

        /// <inheritdoc />
        public async Task<LoLGameImportStatus> Handle(ImportLoLGamesCommand request, CancellationToken cancellationToken)
        {
            var result = LoLGameImportStatus.Done;

            foreach (var matchId in request.MatchIDs)
            {
                // A match ID ends up in a bounded column: free text would overflow it.
                if (!LoLMatchIdFormat.IsValid(matchId))
                {
                    continue;
                }

                var stored = await this.context.LeagueOfLegendsGames
                    .AsNoTracking()
                    .Where(x => x.MatchId == matchId)
                    .Select(x => new { x.GameVersion })
                    .FirstOrDefaultAsync(CancellationToken.None);

                if (!request.ExecuteUpdate)
                {
                    if (stored is null)
                    {
                        await this.Register(matchId, request.Player.Id, cancellationToken);
                    }

                    continue;
                }

                // A game without a version is empty (registered without its details, or left by an import that failed
                // before games were only stored once read): it is filled now.
                if (stored is not null && !string.IsNullOrEmpty(stored.GameVersion))
                {
                    continue;
                }

                var status = await this.Import(matchId);
                if (status == LoLGameImportStatus.Done)
                {
                    continue;
                }

                if (result == LoLGameImportStatus.Done)
                {
                    result = status;
                }

                if (LoLGameImportFailure.StopsBatch(status))
                {
                    break;
                }
            }

            return result;
        }

        /// <summary>
        /// Stores a game without its details, as the caller asked: Riot is not called.
        /// </summary>
        private async Task Register(string matchId, int playerId, CancellationToken cancellationToken)
        {
            this.context.LeagueOfLegendsGames.Add(new LoLGame
            {
                MatchId = matchId,
                LeagueOfLegendsGameParticipants = new List<LoLGameParticipant>
                {
                    new LoLGameParticipant
                    {
                        PlayerId = playerId,
                    },
                },
            });
            await this.context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// Reads a game from Riot and stores it, or fills the empty one.
        /// </summary>
        private async Task<LoLGameImportStatus> Import(string matchId)
        {
            try
            {
                // A scope, so a DbContext, per game: what a failed one leaves tracked must not be saved with the next one,
                // nor with the caller's own changes. Not cancelled with the request: a batch goes to its end.
                await using var scope = this.scopes.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<ISender>()
                    .Send(new UpdateLoLGameCommand { MatchId = matchId, CreateIfMissing = true }, CancellationToken.None);
            }
            catch (DbUpdateException)
            {
                // Two imports of the same game overlapped and the other one won: the game is there, whole, as if this
                // import had come a second later. Anything else rethrows.
                if (!await this.context.LeagueOfLegendsGames.AsNoTracking().AnyAsync(x => x.MatchId == matchId && x.GameVersion != null && x.GameVersion != string.Empty, CancellationToken.None))
                {
                    throw;
                }

                return LoLGameImportStatus.Done;
            }
        }
    }
}
