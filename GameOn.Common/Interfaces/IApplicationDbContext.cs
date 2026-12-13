// <copyright file="IApplicationDbContext.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Common.Interfaces
{
    using GameOn.Domain;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Storage;

    /// <summary>
    /// Application Database Context interface.
    /// </summary>
    public interface IApplicationDbContext
    {
        /// <summary>
        /// Gets or sets Players.
        /// </summary>
        DbSet<Player> Players { get; set; }

        /// <summary>
        /// Gets or sets Platforms.
        /// </summary>
        DbSet<Platform> Platforms { get; set; }

        /// <summary>
        /// Gets or sets FIFA Teams.
        /// </summary>
        DbSet<FifaTeam> FifaTeams { get; set; }

        /// <summary>
        /// Gets or sets GamePlayed.
        /// </summary>
        DbSet<FifaGamePlayed> FifaGamesPlayed { get; set; }

        /// <summary>
        /// Gets or sets TeamPlayer.
        /// </summary>
        DbSet<FifaTeamPlayer> FifaTeamPlayers { get; set; }

        /// <summary>
        /// Gets or sets Highlights.
        /// </summary>
        DbSet<Highlight> Highlights { get; set; }

        /// <summary>
        /// Gets or sets Seasons.
        /// </summary>
        DbSet<Season> Seasons { get; set; }

        /// <summary>
        /// Gets or sets Tournaments.
        /// </summary>
        DbSet<Tournament> Tournaments { get; set; }

        /// <summary>
        /// Gets or sets TournamentPlayers.
        /// </summary>
        DbSet<TournamentPlayer> TournamentPlayers { get; set; }

        /// <summary>
        /// Gets or sets League of Legends Rank History.
        /// </summary>
        DbSet<LeagueOfLegendsRankHistory> LeagueOfLegendsRankHistory { get; set; }

        /// <summary>
        /// Gets or sets League of Legends games.
        /// </summary>
        DbSet<LoLGame> LeagueOfLegendsGames { get; set; }

        /// <summary>
        /// Gets or sets LoL Game Participant.
        /// </summary>
        public DbSet<LoLGameParticipant> LeagueOfLegendsGameParticipants { get; set; }

        /// <summary>
        /// Gets or sets LoL Game Timeline Frame.
        /// </summary>
        public DbSet<LoLGameTimelineFrame> LeagueOfLegendsGameTimelineFrames { get; set; }

        /// <summary>
        /// Gets or sets LoL Game Timeline Frame Participant.
        /// </summary>
        public DbSet<LoLGameTimelineFrameParticipant> LeagueOfLegendsGameTimelineFrameParticipants { get; set; }

        /// <summary>
        /// Gets or sets LoL Game Participant Stats.
        /// </summary>
        public DbSet<LoLGameParticipantStat> LeagueOfLegendsGameParticipantStats { get; set; }

        /// <summary>
        /// Gets or sets LoL Game Participant Challenges.
        /// </summary>
        public DbSet<LoLGameParticipantChallenge> LeagueOfLegendsGameParticipantChallenges { get; set; }

        /// <summary>
        /// Gets or sets LoL Game Participant Rank Changes.
        /// </summary>
        public DbSet<LoLGameParticipantRankChange> LeagueOfLegendsGameParticipantRankChanges { get; set; }

        /// <summary>
        /// Gets or sets the rank readings League clients reported around ranked games.
        /// </summary>
        public DbSet<LoLGameClientRankReport> LeagueOfLegendsGameClientRankReports { get; set; }

        /// <summary>
        /// Gets or sets LoL Game Coach Reports.
        /// </summary>
        public DbSet<LoLGameCoachReport> LeagueOfLegendsGameCoachReports { get; set; }

        /// <summary>
        /// Gets or sets PokeLoL runs.
        /// </summary>
        public DbSet<PokelolRun> PokelolRuns { get; set; }

        /// <summary>
        /// Gets or sets PokeLoL player profiles.
        /// </summary>
        public DbSet<PokelolProfile> PokelolProfiles { get; set; }

        /// <summary>
        /// Gets or sets PokeLoL trade offers.
        /// </summary>
        public DbSet<PokelolTrade> PokelolTrades { get; set; }

        /// <summary>
        /// Gets or sets LoL Queues.
        /// </summary>
        public DbSet<LoLQueue> LeagueOfLegendsQueues { get; set; }

        /// <summary>
        /// Gets or sets League of Legends champion masteries.
        /// </summary>
        public DbSet<LoLChampionMastery> LeagueOfLegendsChampionMasteries { get; set; }

        /// <summary>
        /// Gets or sets League of Legends seasons (one per split since 2023).
        /// </summary>
        public DbSet<LoLSeason> LeagueOfLegendsSeasons { get; set; }

        /// <summary>
        /// Gets or sets League of Legends ranks by season.
        /// </summary>
        public DbSet<LoLRankedSeason> LeagueOfLegendsRankedSeasons { get; set; }

        /// <summary>
        /// Gets or sets League of Legends apex tier cutoffs.
        /// </summary>
        public DbSet<LoLApexCutoff> LeagueOfLegendsApexCutoffs { get; set; }

        /// <summary>
        /// Gets or sets LoL Game Timeline Events.
        /// </summary>
        public DbSet<LoLGameTimelineEvent> LeagueOfLegendsGameTimelineEvents { get; set; }

        /// <summary>
        /// Gets or sets LoL Game Timeline Event Assists.
        /// </summary>
        public DbSet<LoLGameTimelineEventAssist> LeagueOfLegendsGameTimelineEventAssists { get; set; }

        /// <summary>
        /// Gets or sets LoL Game Teams.
        /// </summary>
        public DbSet<LoLGameTeam> LeagueOfLegendsGameTeams { get; set; }

        /// <summary>
        /// Gets or sets Valorant Rank History.
        /// </summary>
        public DbSet<ValorantRankHistory> ValorantRankHistory { get; set; }

        /// <summary>
        /// Gets or sets Valorant Games.
        /// </summary>
        public DbSet<ValGame> ValorantGames { get; set; }

        /// <summary>
        /// Gets or sets Valorant Game Teams.
        /// </summary>
        public DbSet<ValGameTeam> ValorantGameTeams { get; set; }

        /// <summary>
        /// Gets or sets Valorant Game Participants.
        /// </summary>
        public DbSet<ValGameParticipant> ValorantGameParticipants { get; set; }

        /// <summary>
        /// Gets or sets Valorant Game Participant Stats.
        /// </summary>
        public DbSet<ValGameParticipantStat> ValorantGameParticipantStats { get; set; }

        /// <summary>
        /// Gets or sets Valorant Game Rounds.
        /// </summary>
        public DbSet<ValGameRound> ValorantGameRounds { get; set; }

        /// <summary>
        /// Gets or sets Valorant Game Kills.
        /// </summary>
        public DbSet<ValGameKill> ValorantGameKills { get; set; }

        /// <summary>
        /// Gets or sets Valorant Game Round Player Stats.
        /// </summary>
        public DbSet<ValGameRoundPlayerStat> ValorantGameRoundPlayerStats { get; set; }

        /// <summary>
        /// Gets or sets Valorant Game Participant Performances.
        /// </summary>
        public DbSet<ValGameParticipantPerformance> ValorantGameParticipantPerformances { get; set; }

        /// <summary>
        /// Gets or sets Valorant Game Event Player Locations.
        /// </summary>
        public DbSet<ValGameEventPlayerLocation> ValorantGameEventPlayerLocations { get; set; }

        /// <summary>
        /// Gets or sets Valorant Game Round Damages.
        /// </summary>
        public DbSet<ValGameRoundDamage> ValorantGameRoundDamages { get; set; }

        /// <summary>
        /// Gets or sets Valorant Game Participant Accolades.
        /// </summary>
        public DbSet<ValGameParticipantAccolade> ValorantGameParticipantAccolades { get; set; }

        /// <summary>
        /// Gets or sets Valorant Season Results.
        /// </summary>
        public DbSet<ValorantSeasonResult> ValorantSeasonResults { get; set; }

        /// <summary>
        /// Gets or sets Valorant Agent Masteries.
        /// </summary>
        public DbSet<ValorantAgentMastery> ValorantAgentMasteries { get; set; }

        /// <summary>
        /// Gets or sets Valorant Accolade Summaries.
        /// </summary>
        public DbSet<ValorantAccoladeSummary> ValorantAccoladeSummaries { get; set; }

        /// <summary>
        /// Gets or sets Valorant Premier Teams.
        /// </summary>
        public DbSet<ValorantPremierTeam> ValorantPremierTeams { get; set; }

        /// <summary>
        /// Starts a database transaction: the SaveChanges calls made until it is committed land together or not at
        /// all. Disposing it without a commit rolls back; the tracked entities, though, keep their changes, so a
        /// caller that catches the failure must not save with the same context again.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token <see cref="CancellationToken"/>.</param>
        /// <returns>The transaction, to commit then dispose.</returns>
        Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Saves changes to the database context.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token <see cref="CancellationToken"/>.</param>
        /// <returns>Task result as integer.</returns>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
