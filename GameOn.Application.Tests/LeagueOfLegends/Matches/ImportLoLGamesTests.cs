// <copyright file="ImportLoLGamesTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Matches
{
    using GameOn.Application.LeagueOfLegends.Matches.Commands.ImportLoLGames;
    using GameOn.Application.LeagueOfLegends.Matches.Commands.UpdateLoLGame;
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using GameOn.Application.LeagueOfLegends.Summoners.Commands.UpdatePlayerSummoner;
    using GameOn.Domain;
    using Microsoft.Extensions.Logging;
    using Xunit;

    /// <summary>
    /// Imports against a fake Riot: what is stored, what is answered, and what stops a batch.
    /// </summary>
    public sealed class ImportLoLGamesTests : IDisposable
    {
        private const string Game = "EUW1_2000";
        private const string Later = "EUW1_3000";

        private readonly RiotImportHarness app = new();

        /// <inheritdoc/>
        public void Dispose() => this.app.Dispose();

        /// <summary>
        /// A game Riot serves is stored whole, and linked to the tracked account that played it.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ServedGameIsStored()
        {
            this.app.Riot.Serve(Game);

            Assert.Equal(LoLGameImportStatus.Done, await this.app.Import(Game));

            var game = this.app.Stored(Game)!;
            Assert.Equal("16.25.1", game.GameVersion);
            Assert.Equal(420, game.QueueId);
            Assert.Equal(2, game.LeagueOfLegendsGameParticipants.Count);
            Assert.Equal(this.app.Player.Id, game.LeagueOfLegendsGameParticipants.Single(x => x.Puuid == RiotImportHarness.Puuid).PlayerId);
            Assert.Empty(this.app.Logs.Entries);
        }

        /// <summary>
        /// 403 while the witness is served, then 403 again: the game is refused, nothing is stored, one line is logged.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RefusedGameIsConfirmedAndNotStored()
        {
            this.app.Riot.Answer(Game, 403);

            Assert.Equal(LoLGameImportStatus.Refused, await this.app.Import(Game));

            Assert.Equal(new[] { Game, RiotImportHarness.Witness, Game }, this.app.Riot.MatchCalls);
            Assert.Null(this.app.Stored(Game));
            var (level, text, exception) = Assert.Single(this.app.Logs.Entries);
            Assert.Equal(LogLevel.Warning, level);
            Assert.Contains(Game, text);
            Assert.DoesNotContain(RiotImportHarness.Key, text);
            Assert.DoesNotContain('\n', text);
            Assert.Null(exception);
        }

        /// <summary>
        /// The witness is refused too: the key may be the cause, the client has to retry.
        /// </summary>
        /// <param name="witness">What Riot answers for the witness.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(403)]
        [InlineData(401)]
        [InlineData(404)]
        public async Task RefusalIsNotHeldAgainstTheGameWithoutProofThatTheKeyWorks(int witness)
        {
            this.app.Riot.Answer(Game, 403);
            this.app.Riot.Answer(RiotImportHarness.Witness, witness);

            Assert.Equal(LoLGameImportStatus.KeyUnconfirmed, await this.app.Import(Game));

            Assert.Null(this.app.Stored(Game));
        }

        /// <summary>
        /// Without a stored game to compare with, nothing proves that the key works.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RefusalWithoutWitnessIsRetried()
        {
            using var empty = new RiotImportHarness(withWitness: false);
            empty.Riot.Answer(Game, 403);

            Assert.Equal(LoLGameImportStatus.KeyUnconfirmed, await empty.Import(Game));

            Assert.Equal(new[] { Game }, empty.Riot.MatchCalls);
        }

        /// <summary>
        /// A custom game never serves as witness: it came from a League client, Riot may not know it.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task CustomAndEmptyGamesAreNotWitnesses()
        {
            using var other = new RiotImportHarness(withWitness: false);
            other.Db(db =>
            {
                db.LeagueOfLegendsQueues.Add(new LoLQueue { Id = 3140, Map = "Custom" });
                db.LeagueOfLegendsGames.Add(new LoLGame { MatchId = "EUW1_1", GameVersion = "16.1", QueueId = 3140 });
                db.LeagueOfLegendsGames.Add(new LoLGame { MatchId = "EUW1_2", QueueId = 420 });
                return db.SaveChanges();
            });
            other.Riot.Answer(Game, 403);

            Assert.Equal(LoLGameImportStatus.KeyUnconfirmed, await other.Import(Game));

            Assert.Equal(new[] { Game }, other.Riot.MatchCalls);
        }

        /// <summary>
        /// A 403 that does not last is not a refusal.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PassingRefusalStillImportsTheGame()
        {
            this.app.Riot.Serve(Game);
            this.app.Riot.Answer(Game, 403, 200);

            Assert.Equal(LoLGameImportStatus.Done, await this.app.Import(Game));

            Assert.NotNull(this.app.Stored(Game)!.GameVersion);
        }

        /// <summary>
        /// Every failure leaves the database without the game, whichever half of it failed.
        /// </summary>
        /// <param name="answer">What Riot answers; 0 is a dropped connection and 1 a timeout.</param>
        /// <param name="expected">What becomes of the game.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(401, LoLGameImportStatus.KeyUnconfirmed)]
        [InlineData(403, LoLGameImportStatus.Refused)]
        [InlineData(404, LoLGameImportStatus.NotAvailableYet)]
        [InlineData(429, LoLGameImportStatus.RateLimited)]
        [InlineData(500, LoLGameImportStatus.RiotError)]
        [InlineData(503, LoLGameImportStatus.RiotError)]
        [InlineData(0, LoLGameImportStatus.Unreachable)]
        [InlineData(1, LoLGameImportStatus.Unreachable)]
        public async Task FailedImportLeavesNothing(int answer, LoLGameImportStatus expected)
        {
            this.app.Riot.Answer(Game, answer);
            this.app.Riot.Answer(Later, 200);
            this.app.Riot.Answer(Later + "/timeline", answer);

            Assert.Equal(expected, await this.app.Import(Game));
            Assert.Equal(expected, await this.app.Import(Later));

            Assert.Null(this.app.Stored(Game));
            Assert.Null(this.app.Stored(Later));
            Assert.Equal(2, this.app.Logs.Entries.Count);
            Assert.All(this.app.Logs.Entries, x => Assert.Null(x.Exception));
        }

        /// <summary>
        /// An empty game left by an earlier import is filled.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EmptyGameIsFilled()
        {
            this.app.StoreEmpty(Game);
            this.app.Riot.Serve(Game);

            Assert.Equal(LoLGameImportStatus.Done, await this.app.Import(Game));

            var game = this.app.Stored(Game)!;
            Assert.Equal("16.25.1", game.GameVersion);
            Assert.Equal(2, game.LeagueOfLegendsGameParticipants.Count);
        }

        /// <summary>
        /// An empty game Riot refuses stays as it was: nothing is deleted.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RefusedEmptyGameIsLeftAlone()
        {
            this.app.StoreEmpty(Game);
            this.app.Riot.Answer(Game, 403);

            Assert.Equal(LoLGameImportStatus.Refused, await this.app.Import(Game));

            var game = this.app.Stored(Game)!;
            Assert.Null(game.GameVersion);
            Assert.Equal(this.app.Player.Id, Assert.Single(game.LeagueOfLegendsGameParticipants).PlayerId);
        }

        /// <summary>
        /// Without the update, the game is registered for the player and Riot is not called.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task WithoutUpdateTheGameIsOnlyRegistered()
        {
            var command = new ImportLoLGamesCommand { MatchIDs = new List<string> { Game }, Player = this.app.Player, ExecuteUpdate = false };

            Assert.Equal(LoLGameImportStatus.Done, await this.app.Send(command));
            Assert.Equal(LoLGameImportStatus.Done, await this.app.Send(command));

            Assert.Equal(this.app.Player.Id, Assert.Single(this.app.Stored(Game)!.LeagueOfLegendsGameParticipants).PlayerId);
            Assert.Empty(this.app.Riot.Calls);
        }

        /// <summary>
        /// A complete game is not asked again.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StoredGameIsNotAskedAgain()
        {
            Assert.Equal(LoLGameImportStatus.Done, await this.app.Import(RiotImportHarness.Witness));

            Assert.Empty(this.app.Riot.Calls);
        }

        /// <summary>
        /// Two imports of a game overlap, new or empty: the second one finds it stored, once.
        /// </summary>
        /// <param name="empty">Whether an empty game is already stored.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task OverlappingImportsStoreTheGameOnce(bool empty)
        {
            if (empty)
            {
                this.app.StoreEmpty(Game);
            }

            this.app.Riot.Serve(Game);
            var other = LoLGameImportStatus.Refused;
            this.app.Riot.BeforeTimeline = async () => other = await this.app.Import(Game);

            Assert.Equal(LoLGameImportStatus.Done, await this.app.Import(Game));

            Assert.Equal(LoLGameImportStatus.Done, other);
            var game = this.app.Stored(Game)!;
            Assert.Equal("16.25.1", game.GameVersion);
            Assert.Equal(2, game.LeagueOfLegendsGameParticipants.Count);
        }

        /// <summary>
        /// A failure about one game does not cost the next ones theirs.
        /// </summary>
        /// <param name="answer">What Riot answers for the first game.</param>
        /// <param name="expected">What the batch answers.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(403, LoLGameImportStatus.Refused)]
        [InlineData(404, LoLGameImportStatus.NotAvailableYet)]
        [InlineData(500, LoLGameImportStatus.RiotError)]
        public async Task BatchGoesOnAfterOneGame(int answer, LoLGameImportStatus expected)
        {
            this.app.Riot.Answer(Game, answer);
            this.app.Riot.Serve(Later);

            Assert.Equal(expected, await this.app.Import(Game, Later));

            Assert.Null(this.app.Stored(Game));
            Assert.NotNull(this.app.Stored(Later)!.GameVersion);
        }

        /// <summary>
        /// A quota used up, a refused key or a dead network stops the batch: Riot is not asked for the next games.
        /// </summary>
        /// <param name="answer">What Riot answers for everything.</param>
        /// <param name="expected">What the batch answers.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(429, LoLGameImportStatus.RateLimited)]
        [InlineData(403, LoLGameImportStatus.KeyUnconfirmed)]
        [InlineData(0, LoLGameImportStatus.Unreachable)]
        public async Task BatchStopsWhenRiotRefusesEverything(int answer, LoLGameImportStatus expected)
        {
            this.app.Riot.Answer(RiotImportHarness.Witness, answer);
            this.app.Riot.Answer(Game, answer);
            this.app.Riot.Serve(Later);

            Assert.Equal(expected, await this.app.Import(Game, Later));

            Assert.DoesNotContain(Later, this.app.Riot.MatchCalls);
        }

        /// <summary>
        /// A refused game in the player's list: the refresh still stores the rank, the other game and the new Riot ID.
        /// </summary>
        /// <param name="answer">What Riot answers for the first game.</param>
        /// <param name="laterStored">Whether the game after it is imported.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(403, true)]
        [InlineData(429, false)]
        public async Task PlayerRefreshGoesToItsEnd(int answer, bool laterStored)
        {
            this.app.Riot.Answer(Game, answer);
            this.app.Riot.Serve(Later);
            this.app.Riot.ServeJson("/lol/summoner/v4/summoners/by-puuid/" + RiotImportHarness.Puuid, "{\"summonerLevel\":300,\"profileIconId\":7}");
            this.app.Riot.ServeJson("/lol/league/v4/entries/by-puuid/" + RiotImportHarness.Puuid, "[{\"queueType\":\"RANKED_SOLO_5x5\",\"tier\":\"GOLD\",\"rank\":\"II\",\"leaguePoints\":40,\"wins\":10,\"losses\":9}]");
            this.app.Riot.ServeJson($"/lol/match/v5/matches/by-puuid/{RiotImportHarness.Puuid}/ids", $"[\"{Game}\",\"{Later}\"]");

            await this.app.Send(new UpdatePlayerSummonerCommand { Player = new Player { Id = this.app.Player.Id } });

            var player = this.app.Db(db => db.Players.Single(x => x.Id == this.app.Player.Id));
            Assert.Equal(300, player.LolSummonerLevel);
            Assert.Equal(40, this.app.Db(db => db.LeagueOfLegendsRankHistory.Single()).LeaguePoints);
            Assert.Null(this.app.Stored(Game));
            Assert.Equal(laterStored, this.app.Stored(Later) is not null);
            Assert.Equal(laterStored ? "New" : null, player.RiotGamesNickname);
        }

        /// <summary>
        /// Updating a game that is not stored says so, without asking Riot.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateOfAnUnknownGameIsNotStored()
        {
            Assert.Equal(LoLGameImportStatus.NotStored, await this.app.Send(new UpdateLoLGameCommand { MatchId = Game }));

            Assert.Empty(this.app.Riot.Calls);
            Assert.Null(this.app.Stored(Game));
        }

        /// <summary>
        /// A resync Riot refuses keeps the stored game as it was.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RefusedUpdateKeepsTheStoredGame()
        {
            this.app.Riot.Serve(Game);
            await this.app.Import(Game);
            var before = this.app.Stored(Game)!;
            this.app.Riot.Answer(Game, 403);

            Assert.Equal(LoLGameImportStatus.Refused, await this.app.Send(new UpdateLoLGameCommand { MatchId = Game }));

            var after = this.app.Stored(Game)!;
            Assert.NotNull(before.MvpParticipantId);
            Assert.Equal(before.MvpParticipantId, after.MvpParticipantId);
            Assert.Equal(before.LeagueOfLegendsGameParticipants.Select(x => x.Id), after.LeagueOfLegendsGameParticipants.Select(x => x.Id));
        }

        /// <summary>
        /// The answers JungleDiff relies on: only a confirmed refusal is final.
        /// </summary>
        /// <param name="status">What became of the game.</param>
        /// <param name="http">HTTP status.</param>
        /// <param name="code">Code.</param>
        [Theory]
        [InlineData(LoLGameImportStatus.Refused, 422, "riot_refused")]
        [InlineData(LoLGameImportStatus.KeyUnconfirmed, 503, "riot_key_unconfirmed")]
        [InlineData(LoLGameImportStatus.NotAvailableYet, 503, "riot_not_available_yet")]
        [InlineData(LoLGameImportStatus.RateLimited, 429, "riot_rate_limited")]
        [InlineData(LoLGameImportStatus.RiotError, 503, "riot_unavailable")]
        [InlineData(LoLGameImportStatus.Unreachable, 503, "riot_unavailable")]
        public void FailuresHaveTheirAnswer(LoLGameImportStatus status, int http, string code)
        {
            var failure = LoLGameImportFailure.For(status)!;

            Assert.Equal(http, failure.StatusCode);
            Assert.Equal(code, failure.Code);
            Assert.Null(LoLGameImportFailure.For(LoLGameImportStatus.Done));
        }
    }
}
