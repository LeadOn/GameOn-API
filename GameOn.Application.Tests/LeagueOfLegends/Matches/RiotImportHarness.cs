// <copyright file="RiotImportHarness.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Matches
{
    using System.Net;
    using System.Text;
    using GameOn.Application.Common.Players.Services;
    using GameOn.Application.LeagueOfLegends.Matches.Commands.ImportLoLGames;
    using GameOn.Application.LeagueOfLegends.Matches.Services;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using GameOn.External.RiotGames.Implementations;
    using GameOn.External.RiotGames.Interfaces;
    using GameOn.Persistence;
    using MediatR;
    using Microsoft.Data.Sqlite;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// The real handlers and Riot clients, over a throwaway in-memory SQLite database and a fake Riot: no test reaches
    /// the network, a real key or a real database.
    /// </summary>
    internal sealed class RiotImportHarness : IDisposable
    {
        /// <summary>
        /// PUUID of the tracked player.
        /// </summary>
        public const string Puuid = "puuid-of-the-player";

        /// <summary>
        /// A complete game already stored, which Riot serves as long as the key works.
        /// </summary>
        public const string Witness = "EUW1_1000";

        /// <summary>
        /// The key sent to the fake Riot, which no log may hold.
        /// </summary>
        public const string Key = "RGAPI-fake-test-key";

        private readonly SqliteConnection connection = new("Data Source=:memory:");
        private readonly ServiceProvider provider;

        static RiotImportHarness()
        {
            // Process-wide, and only for this test process: the context reads the first one even though SQLite replaces it.
            Environment.SetEnvironmentVariable("DB_CONNECTION_STRING", "not-used-by-the-tests");
            Environment.SetEnvironmentVariable("RIOT_GAMES_ACCOUNT_API_ROUTE", "region.riot.test");
            Environment.SetEnvironmentVariable("RIOT_GAMES_SUMMONER_API_ROUTE", "platform.riot.test");
            Environment.SetEnvironmentVariable("RIOT_GAMES_API_KEY", Key);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="RiotImportHarness"/> class.
        /// </summary>
        /// <param name="withWitness">Whether a complete game is already stored.</param>
        public RiotImportHarness(bool withWitness = true)
        {
            this.connection.Open();

            var services = new ServiceCollection();
            services.AddLogging(x => x.AddProvider(this.Logs).AddFilter("LuckyPennySoftware", LogLevel.None));
            services.AddMediatR(x => x.RegisterServicesFromAssemblyContaining<ImportLoLGamesCommand>());
            services.AddScoped<IApplicationDbContext>(_ => new SqliteGameOnContext(this.connection));
            services.AddScoped<ILoLMatchFetcher, LoLMatchFetcher>();
            services.AddSingleton<IRefreshThrottle, RefreshThrottle>();
            services.AddScoped<IMatchService>(_ => new MatchV5Service(new HttpClient(this.Riot, false)));
            services.AddScoped<ISummonerService>(_ => new SummonerV4Service(new HttpClient(this.Riot, false)));
            services.AddScoped<ILeagueService>(_ => new LeagueV4Service(new HttpClient(this.Riot, false)));
            this.provider = services.BuildServiceProvider();

            using var db = new SqliteGameOnContext(this.connection);
            db.Database.EnsureCreated();
            if (!db.LeagueOfLegendsQueues.Any(x => x.Id == 420))
            {
                db.LeagueOfLegendsQueues.Add(new LoLQueue { Id = 420, Map = "Summoner's Rift", Description = "5v5 Ranked Solo games" });
            }

            this.Player = new Player { Nickname = "Tester", RiotGamesPUUID = Puuid };
            db.Players.Add(this.Player);
            db.SaveChanges();

            if (withWitness)
            {
                db.LeagueOfLegendsGames.Add(new LoLGame { MatchId = Witness, GameVersion = "16.24.1", QueueId = 420, GameStart = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc) });
                db.SaveChanges();
                this.Riot.Serve(Witness);
            }
        }

        /// <summary>
        /// Gets the fake Riot.
        /// </summary>
        public FakeRiot Riot { get; } = new();

        /// <summary>
        /// Gets what was logged.
        /// </summary>
        public LogRecorder Logs { get; } = new();

        /// <summary>
        /// Gets the tracked player.
        /// </summary>
        public Player Player { get; }

        /// <summary>
        /// Sends a request in a scope of its own, like an HTTP request.
        /// </summary>
        /// <typeparam name="T">Answer.</typeparam>
        /// <param name="request">Request.</param>
        /// <returns>The answer.</returns>
        public async Task<T> Send<T>(IRequest<T> request)
        {
            await using var scope = this.provider.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
        }

        /// <summary>
        /// Imports games for the tracked player.
        /// </summary>
        /// <param name="matchIds">Match IDs.</param>
        /// <returns>What became of them.</returns>
        public Task<LoLGameImportStatus> Import(params string[] matchIds)
            => this.Send(new ImportLoLGamesCommand { MatchIDs = matchIds.ToList(), Player = this.Player });

        /// <summary>
        /// Runs something against the database, in a context of its own.
        /// </summary>
        /// <typeparam name="T">Result.</typeparam>
        /// <param name="action">What to run.</param>
        /// <returns>Its result.</returns>
        public T Db<T>(Func<GameOnContext, T> action)
        {
            using var db = new SqliteGameOnContext(this.connection);
            return action(db);
        }

        /// <summary>
        /// Reads a stored game with its participants.
        /// </summary>
        /// <param name="matchId">Match ID.</param>
        /// <returns>The game, or null.</returns>
        public LoLGame? Stored(string matchId)
            => this.Db(db => db.LeagueOfLegendsGames.Include(x => x.LeagueOfLegendsGameParticipants).SingleOrDefault(x => x.MatchId == matchId));

        /// <summary>
        /// Stores the empty game an import left behind when it failed, before games were only stored once read.
        /// </summary>
        /// <param name="matchId">Match ID.</param>
        public void StoreEmpty(string matchId)
            => this.Db(db =>
            {
                db.LeagueOfLegendsGames.Add(new LoLGame { MatchId = matchId, LeagueOfLegendsGameParticipants = new List<LoLGameParticipant> { new() { PlayerId = this.Player.Id } } });
                return db.SaveChanges();
            });

        /// <inheritdoc/>
        public void Dispose()
        {
            this.provider.Dispose();
            this.connection.Dispose();
            this.Riot.Dispose();
            this.Logs.Dispose();
        }

        /// <summary>
        /// Riot, answering what a test decided for each path.
        /// </summary>
        internal sealed class FakeRiot : HttpMessageHandler
        {
            private const string Timeline = "{\"info\":{\"frameInterval\":60000,\"participants\":[{\"participantId\":1,\"puuid\":\"" + Puuid + "\"}],\"frames\":[]}}";

            private readonly Dictionary<string, Queue<Func<HttpResponseMessage>>> answers = new();

            /// <summary>
            /// Gets the paths called, in order.
            /// </summary>
            public List<string> Calls { get; } = new();

            /// <summary>
            /// Gets the match-v5 calls, as the match ID with its suffix.
            /// </summary>
            public List<string> MatchCalls => this.Calls.Where(x => x.StartsWith(MatchPath(string.Empty))).Select(x => x[MatchPath(string.Empty).Length..]).ToList();

            /// <summary>
            /// Gets or sets something to run once, before the next timeline is answered.
            /// </summary>
            public Func<Task>? BeforeTimeline { get; set; }

            /// <summary>
            /// Decides the answers of a match path, in order; the last one is repeated.
            /// </summary>
            /// <param name="match">Match ID, with <c>/timeline</c> for its timeline.</param>
            /// <param name="statuses">Statuses; 0 is a dropped connection and 1 a timeout.</param>
            public void Answer(string match, params int[] statuses)
                => this.AnswerPath(MatchPath(match), statuses.Select(x => (Func<HttpResponseMessage>)(() => x switch
                {
                    0 => throw new HttpRequestException("Connection refused"),
                    1 => throw new TaskCanceledException("Timeout"),
                    200 => Json(match.EndsWith("/timeline") ? Timeline : Match(match)),
                    _ => new HttpResponseMessage((HttpStatusCode)x) { Content = new StringContent("{\"status\":{\"message\":\"Forbidden\"}}") },
                })).ToArray());

            /// <summary>
            /// Serves a game and its timeline.
            /// </summary>
            /// <param name="matchId">Match ID.</param>
            public void Serve(string matchId)
            {
                this.Answer(matchId, 200);
                this.Answer(matchId + "/timeline", 200);
            }

            /// <summary>
            /// Serves a JSON document.
            /// </summary>
            /// <param name="path">Path.</param>
            /// <param name="json">Document.</param>
            public void ServeJson(string path, string json) => this.AnswerPath(path, () => Json(json));

            /// <inheritdoc/>
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var path = request.RequestUri!.AbsolutePath;
                this.Calls.Add(path);

                if (path.EndsWith("/timeline") && this.BeforeTimeline is { } before)
                {
                    this.BeforeTimeline = null;
                    await before();
                }

                if (!this.answers.TryGetValue(path, out var queue))
                {
                    throw new InvalidOperationException($"Unexpected call to {path}.");
                }

                return (queue.Count > 1 ? queue.Dequeue() : queue.Peek())();
            }

            private static string MatchPath(string match) => "/lol/match/v5/matches/" + match;

            private static HttpResponseMessage Json(string json)
                => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

            private static string Match(string matchId)
            {
                // The game ID orders the games in time: a higher one was played later.
                var number = long.Parse(matchId.Split('_')[1]);
                var start = new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero).AddMinutes(number).ToUnixTimeMilliseconds();
                return $$$"""
                    {"info":{"gameId":{{{number}}},"gameVersion":"16.25.1","queueId":420,"gameStartTimestamp":{{{start}}},"gameEndTimestamp":{{{start + 1_800_000}}},
                    "teams":[{"teamId":100,"win":true},{"teamId":200,"win":false}],
                    "participants":[
                    {"puuid":"{{{Puuid}}}","riotIdGameName":"New","riotIdTagline":"EUW","championId":1,"championName":"Annie","teamId":100,"win":true,"kills":5},
                    {"puuid":"someone-else","riotIdGameName":"Other","riotIdTagline":"EUW","championId":2,"championName":"Olaf","teamId":200,"win":false}]}}
                    """;
            }

            private void AnswerPath(string path, params Func<HttpResponseMessage>[] queue)
                => this.answers[path] = new Queue<Func<HttpResponseMessage>>(queue);
        }

        /// <summary>
        /// Keeps every warning and error logged.
        /// </summary>
        internal sealed class LogRecorder : ILoggerProvider, ILogger
        {
            /// <summary>
            /// Gets the entries: level, text and exception.
            /// </summary>
            public List<(LogLevel Level, string Text, Exception? Exception)> Entries { get; } = new();

            /// <inheritdoc/>
            public ILogger CreateLogger(string categoryName) => this;

            /// <inheritdoc/>
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            /// <inheritdoc/>
            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

            /// <inheritdoc/>
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (this.IsEnabled(logLevel))
                {
                    this.Entries.Add((logLevel, formatter(state, exception), exception));
                }
            }

            /// <inheritdoc/>
            public void Dispose()
            {
            }
        }

        private sealed class SqliteGameOnContext : GameOnContext
        {
            private readonly SqliteConnection connection;

            public SqliteGameOnContext(SqliteConnection connection)
            {
                this.connection = connection;
            }

            protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseSqlite(this.connection);
        }
    }
}
