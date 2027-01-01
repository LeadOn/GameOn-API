// <copyright file="GameOnContext.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Persistence
{
    using GameOn.Common.Exceptions;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Storage;
    using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

    /// <summary>
    /// GameOn database context.
    /// </summary>
    public class GameOnContext : DbContext, IApplicationDbContext
    {
        // SQL Connection string
        private readonly string connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING") ?? throw new MissingEnvironmentVariableException("DB_CONNECTION_STRING");

        /// <summary>
        /// Gets or sets Players.
        /// </summary>
        public DbSet<Player> Players { get; set; } = null!;

        /// <summary>
        /// Gets or sets Platforms.
        /// </summary>
        public DbSet<Platform> Platforms { get; set; } = null!;

        /// <summary>
        /// Gets or sets FIFA Teams.
        /// </summary>
        public DbSet<FifaTeam> FifaTeams { get; set; } = null!;

        /// <summary>
        /// Gets or sets GamePlayed.
        /// </summary>
        public DbSet<FifaGamePlayed> FifaGamesPlayed { get; set; } = null!;

        /// <summary>
        /// Gets or sets TeamPlayer.
        /// </summary>
        public DbSet<FifaTeamPlayer> FifaTeamPlayers { get; set; } = null!;

        /// <summary>
        /// Gets or sets Highlights.
        /// </summary>
        public DbSet<Highlight> Highlights { get; set; } = null!;

        /// <summary>
        /// Gets or sets Seasons.
        /// </summary>
        public DbSet<Season> Seasons { get; set; } = null!;

        /// <summary>
        /// Gets or sets Tournaments.
        /// </summary>
        public DbSet<Tournament> Tournaments { get; set; } = null!;

        /// <summary>
        /// Gets or sets TournamentPlayers.
        /// </summary>
        public DbSet<TournamentPlayer> TournamentPlayers { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Rank History.
        /// </summary>
        public DbSet<LeagueOfLegendsRankHistory> LeagueOfLegendsRankHistory { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Game.
        /// </summary>
        public DbSet<LoLGame> LeagueOfLegendsGames { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Game Participant.
        /// </summary>
        public DbSet<LoLGameParticipant> LeagueOfLegendsGameParticipants { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Game Timeline Frame.
        /// </summary>
        public DbSet<LoLGameTimelineFrame> LeagueOfLegendsGameTimelineFrames { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Game Timeline Frame Participant.
        /// </summary>
        public DbSet<LoLGameTimelineFrameParticipant> LeagueOfLegendsGameTimelineFrameParticipants { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Game Participant Stats.
        /// </summary>
        public DbSet<LoLGameParticipantStat> LeagueOfLegendsGameParticipantStats { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Game Participant Challenges.
        /// </summary>
        public DbSet<LoLGameParticipantChallenge> LeagueOfLegendsGameParticipantChallenges { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Game Participant Rank Changes.
        /// </summary>
        public DbSet<LoLGameParticipantRankChange> LeagueOfLegendsGameParticipantRankChanges { get; set; } = null!;

        /// <summary>
        /// Gets or sets the rank readings League clients reported around ranked games.
        /// </summary>
        public DbSet<LoLGameClientRankReport> LeagueOfLegendsGameClientRankReports { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Game Coach Reports.
        /// </summary>
        public DbSet<LoLGameCoachReport> LeagueOfLegendsGameCoachReports { get; set; } = null!;

        /// <summary>
        /// Gets or sets PokeLoL runs.
        /// </summary>
        public DbSet<PokelolRun> PokelolRuns { get; set; } = null!;

        /// <summary>
        /// Gets or sets PokeLoL player profiles.
        /// </summary>
        public DbSet<PokelolProfile> PokelolProfiles { get; set; } = null!;

        /// <summary>
        /// Gets or sets PokeLoL trade offers.
        /// </summary>
        public DbSet<PokelolTrade> PokelolTrades { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Queues.
        /// </summary>
        public DbSet<LoLQueue> LeagueOfLegendsQueues { get; set; } = null!;

        /// <summary>
        /// Gets or sets League of Legends champion masteries.
        /// </summary>
        public DbSet<LoLChampionMastery> LeagueOfLegendsChampionMasteries { get; set; } = null!;

        /// <summary>
        /// Gets or sets League of Legends seasons (one per split since 2023).
        /// </summary>
        public DbSet<LoLSeason> LeagueOfLegendsSeasons { get; set; } = null!;

        /// <summary>
        /// Gets or sets League of Legends ranks by season.
        /// </summary>
        public DbSet<LoLRankedSeason> LeagueOfLegendsRankedSeasons { get; set; } = null!;

        /// <summary>
        /// Gets or sets League of Legends apex tier cutoffs.
        /// </summary>
        public DbSet<LoLApexCutoff> LeagueOfLegendsApexCutoffs { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Game Timeline Events.
        /// </summary>
        public DbSet<LoLGameTimelineEvent> LeagueOfLegendsGameTimelineEvents { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Game Timeline Event Assists.
        /// </summary>
        public DbSet<LoLGameTimelineEventAssist> LeagueOfLegendsGameTimelineEventAssists { get; set; } = null!;

        /// <summary>
        /// Gets or sets LoL Game Teams.
        /// </summary>
        public DbSet<LoLGameTeam> LeagueOfLegendsGameTeams { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Rank History.
        /// </summary>
        public DbSet<ValorantRankHistory> ValorantRankHistory { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Games.
        /// </summary>
        public DbSet<ValGame> ValorantGames { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Game Teams.
        /// </summary>
        public DbSet<ValGameTeam> ValorantGameTeams { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Game Participants.
        /// </summary>
        public DbSet<ValGameParticipant> ValorantGameParticipants { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Game Participant Stats.
        /// </summary>
        public DbSet<ValGameParticipantStat> ValorantGameParticipantStats { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Game Rounds.
        /// </summary>
        public DbSet<ValGameRound> ValorantGameRounds { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Game Kills.
        /// </summary>
        public DbSet<ValGameKill> ValorantGameKills { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Game Round Player Stats.
        /// </summary>
        public DbSet<ValGameRoundPlayerStat> ValorantGameRoundPlayerStats { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Game Participant Performances.
        /// </summary>
        public DbSet<ValGameParticipantPerformance> ValorantGameParticipantPerformances { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Game Event Player Locations.
        /// </summary>
        public DbSet<ValGameEventPlayerLocation> ValorantGameEventPlayerLocations { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Game Round Damages.
        /// </summary>
        public DbSet<ValGameRoundDamage> ValorantGameRoundDamages { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Game Participant Accolades.
        /// </summary>
        public DbSet<ValGameParticipantAccolade> ValorantGameParticipantAccolades { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Season Results.
        /// </summary>
        public DbSet<ValorantSeasonResult> ValorantSeasonResults { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Agent Masteries.
        /// </summary>
        public DbSet<ValorantAgentMastery> ValorantAgentMasteries { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Accolade Summaries.
        /// </summary>
        public DbSet<ValorantAccoladeSummary> ValorantAccoladeSummaries { get; set; } = null!;

        /// <summary>
        /// Gets or sets Valorant Premier Teams.
        /// </summary>
        public DbSet<ValorantPremierTeam> ValorantPremierTeams { get; set; } = null!;

        /// <inheritdoc />
        public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
            => this.Database.BeginTransactionAsync(cancellationToken);

        /// <inheritdoc />
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
            => optionsBuilder.UseSqlServer(this.connectionString);

        /// <inheritdoc />
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Player>(entity =>
            {
                entity.ToTable("Player");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.KeycloakId)
                    .HasMaxLength(Player.KeycloakIdMaxLength)
                    .HasColumnName("keycloak_id");

                entity.Property(e => e.FullName)
                    .HasColumnName("full_name")
                    .HasMaxLength(Player.FullNameMaxLength);

                entity.Property(e => e.Nickname)
                    .HasColumnName("nickname")
                    .IsRequired()
                    .HasMaxLength(Player.NicknameMaxLength);

                entity.Property(e => e.ProfilePictureUrl)
                    .HasColumnName("profile_picture_url")
                    .HasMaxLength(500);

                entity.Property(e => e.CreatedOn)
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00))
                    .HasColumnName("created_on");

                entity.Property(e => e.Archived)
                    .HasDefaultValue(false)
                    .HasColumnName("archived");

                // No HasDefaultValue here on purpose: EF omits a property equal to its CLR default from
                // the INSERT, so a database default of true would silently drag every new account into
                // the crew. Existing rows were flipped to true by the migration instead.
                entity.Property(e => e.InCrew)
                    .HasColumnName("in_crew");

                // No HasDefaultValue either: nobody has access until an admin gives it.
                entity.Property(e => e.PokelolAccess)
                    .HasColumnName("pokelol_access");

                entity.Property(e => e.PokelolAccessSince)
                    .HasColumnName("pokelol_access_since");

                entity.Property(e => e.RiotGamesNickname)
                    .HasColumnName("riot_games_nickname")
                    .HasMaxLength(Player.RiotGamesNicknameMaxLength);

                entity.Property(e => e.RiotGamesTagLine)
                    .HasColumnName("riot_games_tag_line")
                    .HasMaxLength(Player.RiotGamesTagLineMaxLength);

                entity.Property(e => e.RiotGamesPUUID)
                    .HasColumnName("riot_games_puuid")
                    .HasMaxLength(150);

                entity.Property(e => e.LolIconId)
                    .HasColumnName("lol_icon_id");

                entity.Property(e => e.LolRefreshedOn)
                    .HasColumnName("lol_refreshed_on");

                entity.Property(e => e.LolChallengePoints)
                    .HasColumnName("lol_challenge_points");

                entity.Property(e => e.LolChallengeLevel)
                    .HasColumnName("lol_challenge_level")
                    .HasMaxLength(Player.LolChallengeLevelMaxLength);

                entity.Property(e => e.LolChallengePercentile)
                    .HasColumnName("lol_challenge_percentile");

                entity.Property(e => e.LolTitleId)
                    .HasColumnName("lol_title_id")
                    .HasMaxLength(Player.LolTitleIdMaxLength);

                entity.Property(e => e.LolTitle)
                    .HasColumnName("lol_title")
                    .HasMaxLength(Player.LolTitleMaxLength);

                entity.Property(e => e.LolExtrasRefreshedOn)
                    .HasColumnName("lol_extras_refreshed_on");

                entity.Property(e => e.LolHonorLevel)
                    .HasColumnName("lol_honor_level");

                entity.Property(e => e.LolHonorCheckpoint)
                    .HasColumnName("lol_honor_checkpoint");

                entity.Property(e => e.LolHonorReadOn)
                    .HasColumnName("lol_honor_read_on");

                entity.Property(e => e.ValorantPuuid)
                    .HasColumnName("valorant_puuid")
                    .HasMaxLength(100);

                entity.Property(e => e.ValorantAccountLevel)
                    .HasColumnName("valorant_account_level");

                entity.Property(e => e.ValorantPlayerCardId)
                    .HasColumnName("valorant_player_card_id")
                    .HasMaxLength(100);

                entity.Property(e => e.ValorantPlayerTitleId)
                    .HasColumnName("valorant_player_title_id")
                    .HasMaxLength(100);

                entity.Property(e => e.ValorantRegion)
                    .HasColumnName("valorant_region")
                    .HasMaxLength(20);

                entity.Property(e => e.ValorantRefreshedOn)
                    .HasColumnName("valorant_refreshed_on");

                entity.Property(e => e.ValorantPeakTierId)
                    .HasColumnName("valorant_peak_tier_id");

                entity.Property(e => e.ValorantPeakTierName)
                    .HasColumnName("valorant_peak_tier_name")
                    .HasMaxLength(50);

                entity.Property(e => e.ValorantPeakRr)
                    .HasColumnName("valorant_peak_rr");

                entity.Property(e => e.ValorantPeakSeasonShort)
                    .HasColumnName("valorant_peak_season_short")
                    .HasMaxLength(20);

                entity.Property(e => e.ValorantRankProtectionShields)
                    .HasColumnName("valorant_rank_protection_shields");

                entity.Property(e => e.ValorantRankProtectionStatus)
                    .HasColumnName("valorant_rank_protection_status")
                    .HasMaxLength(100);

                entity.Property(e => e.ValorantIsAtRankProtectedTier)
                    .HasColumnName("valorant_is_at_rank_protected_tier");

                entity.Property(e => e.ValorantGamesNeededForRating)
                    .HasColumnName("valorant_games_needed_for_rating");

                entity.Property(e => e.ValorantGamesNeededForLeaderboard)
                    .HasColumnName("valorant_games_needed_for_leaderboard");

                entity.Property(e => e.ValorantLeaderboardRank)
                    .HasColumnName("valorant_leaderboard_rank");

                entity.Property(e => e.ValorantLeaderboardUpdatedOn)
                    .HasColumnName("valorant_leaderboard_updated_on");

                entity.Property(e => e.ValorantIsActRankBadgeHidden)
                    .HasColumnName("valorant_is_act_rank_badge_hidden");

                entity.Property(e => e.ValorantIsLeaderboardAnonymized)
                    .HasColumnName("valorant_is_leaderboard_anonymized");

                entity.Property(e => e.ValorantPeakRankingSchema)
                    .HasColumnName("valorant_peak_ranking_schema")
                    .HasMaxLength(100);

                entity.Property(e => e.ValorantLifetimePrestigeJson)
                    .HasColumnName("valorant_lifetime_prestige_json");

                entity.Property(e => e.ValorantPremierTeamId)
                    .HasColumnName("valorant_premier_team_id")
                    .HasMaxLength(100);

                entity.Property(e => e.ValorantPremierRole)
                    .HasColumnName("valorant_premier_role")
                    .HasMaxLength(100);

                entity.Property(e => e.ValorantExtrasRefreshedOn)
                    .HasColumnName("valorant_extras_refreshed_on");

                entity.Property(e => e.ValorantPremierJoinedOn)
                    .HasColumnName("valorant_premier_joined_on");

                entity.Property(e => e.PrimaryPlayerId)
                    .HasColumnName("primary_player_id");

                entity.HasIndex(e => e.PrimaryPlayerId);

                // Self-referencing: a smurf account points at the primary account it belongs to.
                // Restrict rather than cascade, both because SQL Server refuses cascades on a self
                // reference and because unlinking a smurf must never delete its games and rank history.
                entity.HasOne(e => e.PrimaryPlayer)
                    .WithMany(e => e.SmurfAccounts)
                    .HasForeignKey(e => e.PrimaryPlayerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Tournament>(entity =>
            {
                entity.ToTable("Tournament");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Name)
                    .HasColumnName("name")
                    .HasMaxLength(Tournament.NameMaxLength)
                    .IsRequired();

                entity.Property(e => e.Description)
                    .HasColumnName("description")
                    .HasMaxLength(Tournament.TextMaxLength)
                    .IsRequired();

                entity.Property(e => e.State)
                    .HasColumnName("state")
                    .IsRequired()
                    .HasDefaultValue(TournamentStates.Draft);

                entity.Property(e => e.LogoUrl)
                    .HasColumnName("logo_url")
                    .HasMaxLength(Tournament.UrlMaxLength);

                entity.Property(e => e.Phase2ChallongeUrl)
                    .HasColumnName("phase2_challonge_url")
                    .HasMaxLength(Tournament.UrlMaxLength);

                entity.Property(e => e.PlannedFrom)
                    .HasColumnName("planned_from")
                    .IsRequired()
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                entity.Property(e => e.PlannedTo)
                    .HasColumnName("planned_to")
                    .IsRequired()
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                entity.Property(e => e.WinnerId)
                    .HasColumnName("winner_id");

                entity.Property(e => e.Rules)
                    .HasColumnName("rules")
                    .HasMaxLength(Tournament.TextMaxLength);

                entity.Property(e => e.WinPoints)
                    .HasColumnName("win_points")
                    .HasDefaultValue(3);

                entity.Property(e => e.LoosePoints)
                    .HasColumnName("loose_points")
                    .HasDefaultValue(0);

                entity.Property(e => e.DrawPoints)
                    .HasColumnName("draw_points")
                    .HasDefaultValue(1);

                entity.Property(e => e.Featured)
                    .HasColumnName("featured")
                    .HasDefaultValue(false);

                entity.Property(e => e.PhaseOneDoubleRound)
                    .HasColumnName("phase_one_double_round")
                    .HasDefaultValue(false);

                entity.HasOne(e => e.Winner)
                    .WithMany(f => f.TournamentsWon)
                    .HasForeignKey(e => e.WinnerId)
                    .HasConstraintName("FK_Tournament_Player_Winner")
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<TournamentPlayer>(entity =>
            {
                entity.ToTable("TournamentPlayer");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id")
                    .IsRequired();

                entity.Property(e => e.FifaTeamId)
                    .HasColumnName("fifa_team_id")
                    .IsRequired();

                entity.Property(e => e.TournamentId)
                   .HasColumnName("tournament_id")
                   .IsRequired();

                entity.Property(e => e.JoinedAt)
                    .HasColumnName("joined_at")
                    .IsRequired()
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                entity.Property(e => e.Phase1Score)
                    .HasColumnName("phase_1_score");

                entity.HasOne(e => e.Player)
                      .WithMany(f => f.TournamentPlayed)
                      .HasForeignKey(e => e.PlayerId)
                      .HasConstraintName("FK_TournamentPlayer_Player")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Tournament)
                      .WithMany(f => f.Players)
                      .HasForeignKey(e => e.TournamentId)
                      .HasConstraintName("FK_TournamentPlayer_Tournament")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.FifaTeam)
                      .WithMany(f => f.TournamentPlayers)
                      .HasForeignKey(e => e.FifaTeamId)
                      .HasConstraintName("FK_TournamentPlayer_FifaTeam")
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Season>(entity =>
            {
                entity.ToTable("Season");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Name)
                    .HasColumnName("name")
                    .HasMaxLength(50)
                    .IsRequired();
            });

            modelBuilder.Entity<Platform>(entity =>
            {
                entity.ToTable("Platform");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Name)
                    .HasColumnName("name")
                    .IsRequired()
                    .HasMaxLength(Platform.NameMaxLength);
            });

            modelBuilder.Entity<FifaTeam>(entity =>
            {
                entity.ToTable("FifaTeam");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Name)
                    .HasColumnName("name")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Type)
                    .HasColumnName("type")
                    .IsRequired()
                    .HasDefaultValue(0);
            });

            modelBuilder.Entity<FifaGamePlayed>(entity =>
            {
                entity.ToTable("FifaGamePlayed");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayedOn)
                    .HasColumnName("played_on")
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                entity.Property(e => e.Team1Id)
                    .HasColumnName("team_1_id")
                    .HasDefaultValue(1);

                entity.Property(e => e.Team2Id)
                    .HasColumnName("team_2_id")
                    .HasDefaultValue(1);

                entity.Property(e => e.TeamScore1)
                    .HasColumnName("team_score_1")
                    .HasDefaultValue(0)
                    .HasMaxLength(100);

                entity.Property(e => e.TeamScore2)
                    .HasColumnName("team_score_2")
                    .HasDefaultValue(0)
                    .HasMaxLength(100);

                entity.Property(e => e.PlatformId)
                    .HasColumnName("platform_id");

                entity.Property(e => e.Phase)
                    .HasColumnName("phase");

                entity.Property(e => e.CreatedById)
                    .HasColumnName("created_by_id");

                entity.Property(e => e.SeasonId)
                    .HasColumnName("season_id")
                    .IsRequired();

                entity.Property(e => e.IsPlayed)
                    .HasColumnName("is_played")
                    .IsRequired();

                entity.Property(e => e.TournamentId)
                    .HasColumnName("tournament_id");

                entity.HasOne(e => e.Team1)
                    .WithMany(f => f.GamesPlayedTeam1)
                    .HasForeignKey(e => e.Team1Id)
                    .HasConstraintName("FK_FifaGamePlayed_FifaTeam1")
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Team2)
                    .WithMany(f => f.GamesPlayedTeam2)
                    .HasForeignKey(e => e.Team2Id)
                    .HasConstraintName("FK_FifaGamePlayed_FifaTeam2")
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Platform)
                    .WithMany(f => f.GamesPlayed)
                    .HasForeignKey(e => e.PlatformId)
                    .HasConstraintName("FK_FifaGamePlayed_Platform")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.CreatedBy)
                    .WithMany(f => f.FifaGameCreated)
                    .HasForeignKey(e => e.CreatedById)
                    .HasConstraintName("FK_FifaGamePlayed_Player_Created_By")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Season)
                    .WithMany(f => f.FifaGamePlayed)
                    .HasForeignKey(e => e.SeasonId)
                    .HasConstraintName("FK_FifaGamePlayed_Season")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Tournament)
                    .WithMany(f => f.Games)
                    .HasForeignKey(e => e.TournamentId)
                    .HasConstraintName("FK_FifaGamePlayed_Tournament")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Highlight>(entity =>
            {
                entity.ToTable("Highlight");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Name)
                    .HasColumnName("name")
                    .IsRequired()
                    .HasMaxLength(Highlight.NameMaxLength);

                entity.Property(e => e.Description)
                    .HasColumnName("description")
                    .HasMaxLength(Highlight.DescriptionMaxLength);

                entity.Property(e => e.CreatedById)
                    .IsRequired()
                    .HasColumnName("created_by_id");

                entity.Property(e => e.FifaGameId)
                    .IsRequired()
                    .HasColumnName("fifa_game_id");

                entity.Property(e => e.ExternalUrl)
                    .HasColumnName("external_url")
                    .HasMaxLength(Highlight.ExternalUrlMaxLength);

                entity.HasOne(e => e.CreatedBy)
                    .WithMany(f => f.Highlights)
                    .HasForeignKey(e => e.CreatedById)
                    .HasConstraintName("FK_Highlight_Player_Created_By")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.FifaGame)
                    .WithMany(f => f.Highlights)
                    .HasForeignKey(e => e.FifaGameId)
                    .HasConstraintName("FK_FifaGame_Highlight")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<FifaTeamPlayer>(entity =>
            {
                entity.ToTable("FifaTeamPlayer");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayerId)
                    .IsRequired()
                    .HasColumnName("player_id");

                entity.Property(e => e.FifaGameId)
                    .IsRequired()
                    .HasColumnName("fifa_game_id");

                entity.Property(e => e.Team)
                    .IsRequired()
                    .HasDefaultValue(0)
                    .HasColumnName("team");

                entity.HasOne(e => e.Player)
                    .WithMany(f => f.FifaTeamPlayers)
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_FifaTeamPlayer_Player")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.FifaGamePlayed)
                    .WithMany(f => f.TeamPlayers)
                    .HasForeignKey(e => e.FifaGameId)
                    .HasConstraintName("FK_FifaTeamPlayer_FifaGamePlayed")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LeagueOfLegendsRankHistory>(entity =>
            {
                entity.ToTable("LeagueOfLegendsRankHistory");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id")
                    .IsRequired();

                entity.Property(e => e.CreatedOn)
                    .HasColumnName("created_on")
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                entity.Property(e => e.QueueType)
                    .HasColumnName("queue_type")
                    .HasMaxLength(100);

                entity.Property(e => e.Tier)
                    .HasColumnName("tier")
                    .HasMaxLength(Domain.LeagueOfLegendsRankHistory.TierMaxLength);

                entity.Property(e => e.Rank)
                    .HasColumnName("rank")
                    .HasMaxLength(100);

                entity.Property(e => e.LeaguePoints)
                    .HasColumnName("league_points");

                entity.Property(e => e.Wins)
                    .HasColumnName("wins");

                entity.Property(e => e.Losses)
                    .HasColumnName("losses");

                entity.Property(e => e.HotStreak)
                    .HasColumnName("hot_streak");

                entity.Property(e => e.Veteran)
                    .HasColumnName("veteran");

                entity.Property(e => e.FreshBlood)
                    .HasColumnName("fresh_blood");

                entity.Property(e => e.Inactive)
                    .HasColumnName("inactive");

                entity.Property(e => e.SeasonId)
                    .HasColumnName("season_id");

                entity.HasIndex(e => e.SeasonId);

                entity.HasOne(e => e.Player)
                      .WithMany(f => f.LeagueOfLegendsRankHistory)
                      .HasConstraintName("FK_Player_LoLRankHistory")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Season)
                      .WithMany()
                      .HasForeignKey(e => e.SeasonId)
                      .HasConstraintName("FK_LoLSeason_LeagueOfLegendsRankHistory")
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<ValorantRankHistory>(entity =>
            {
                entity.ToTable("ValorantRankHistory");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id")
                    .IsRequired();

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .HasMaxLength(100);

                entity.Property(e => e.SeasonId)
                    .HasColumnName("season_id")
                    .HasMaxLength(100);

                entity.Property(e => e.SeasonShort)
                    .HasColumnName("season_short")
                    .HasMaxLength(20);

                entity.Property(e => e.TierId)
                    .HasColumnName("tier_id");

                entity.Property(e => e.TierName)
                    .HasColumnName("tier_name")
                    .HasMaxLength(50);

                entity.Property(e => e.RankedRating)
                    .HasColumnName("ranked_rating");

                entity.Property(e => e.Elo)
                    .HasColumnName("elo");

                entity.Property(e => e.LastChange)
                    .HasColumnName("last_change");

                entity.Property(e => e.RefundedRr)
                    .HasColumnName("refunded_rr");

                entity.Property(e => e.WasDerankProtected)
                    .HasColumnName("was_derank_protected");

                entity.Property(e => e.MapId)
                    .HasColumnName("map_id")
                    .HasMaxLength(200);

                entity.Property(e => e.MapName)
                    .HasColumnName("map_name")
                    .HasMaxLength(50);

                entity.Property(e => e.QueueId)
                    .HasColumnName("queue_id")
                    .HasMaxLength(100);

                entity.Property(e => e.MatchLengthMs)
                    .HasColumnName("match_length_ms");

                entity.Property(e => e.TierBeforeId)
                    .HasColumnName("tier_before_id");

                entity.Property(e => e.TierBeforeName)
                    .HasColumnName("tier_before_name")
                    .HasMaxLength(100);

                entity.Property(e => e.RrBeforeUpdate)
                    .HasColumnName("rr_before_update");

                entity.Property(e => e.RrPerformanceBonus)
                    .HasColumnName("rr_performance_bonus");

                entity.Property(e => e.RrPenalty)
                    .HasColumnName("rr_penalty");

                entity.Property(e => e.AfkPenalty)
                    .HasColumnName("afk_penalty");

                entity.Property(e => e.NewMapIncentiveRrForgiven)
                    .HasColumnName("new_map_incentive_rr_forgiven");

                entity.Property(e => e.IsPlacementMatch)
                    .HasColumnName("is_placement_match");

                entity.Property(e => e.WasDerankProtectionReplenished)
                    .HasColumnName("was_derank_protection_replenished");

                entity.Property(e => e.RrDelta)
                    .HasColumnName("rr_delta");

                entity.Property(e => e.CreatedOn)
                    .HasColumnName("created_on")
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                entity.HasIndex(e => new { e.PlayerId, e.CreatedOn });
                entity.HasIndex(e => new { e.PlayerId, e.MatchId });

                entity.HasOne(e => e.Player)
                    .WithMany(f => f.ValorantRankHistory)
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_Player_ValorantRankHistory")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LoLGame>(entity =>
            {
                entity.ToTable("LeagueOfLegendsGame");

                entity.Property(e => e.GameId)
                    .HasColumnName("game_id");

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .IsRequired()
                    .HasMaxLength(LoLGame.MatchIdMaxLength);

                entity.HasKey(e => e.MatchId);

                entity.Property(e => e.EndOfGameResult)
                    .HasColumnName("end_of_game_result")
                    .HasMaxLength(LoLGame.EndOfGameResultMaxLength);

                entity.Property(e => e.GameVersion)
                    .HasColumnName("game_version")
                    .HasMaxLength(LoLGame.GameVersionMaxLength);

                entity.Property(e => e.RetrievedOn)
                    .HasColumnName("retrieved_on")
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                entity.Property(e => e.GameStart)
                    .HasColumnName("game_start")
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                entity.Property(e => e.GameEnd)
                    .HasColumnName("game_end")
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                entity.Property(e => e.WinningTeamId)
                    .HasColumnName("winning_team_id");

                entity.Property(e => e.IsRemake)
                    .HasColumnName("is_remake")
                    .HasDefaultValue(false);

                entity.Property(e => e.QueueId)
                    .HasColumnName("queue_id");

                entity.Property(e => e.FrameInterval)
                    .HasColumnName("frame_interval");

                entity.Property(e => e.MvpParticipantId)
                    .HasColumnName("mvp_participant_id");

                entity.Property(e => e.AceParticipantId)
                    .HasColumnName("ace_participant_id");

                entity.HasMany(e => e.LeagueOfLegendsGameParticipants)
                    .WithOne(f => f.Game)
                    .HasForeignKey(f => f.MatchId)
                    .HasConstraintName("FK_LoL_Games_Participants")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Queue)
                    .WithMany(f => f.LeagueOfLegendsGames)
                    .HasForeignKey(e => e.QueueId)
                    .HasConstraintName("FK_LoLGame_LoLQueue")
                    .OnDelete(DeleteBehavior.SetNull);

                // Restrict (not Cascade/SetNull): LoLGame already cascades to LoLGameParticipant via
                // FK_LoL_Games_Participants above, SQL Server refuses a second path back to the same
                // table. UpdateLoLGameCommandHandler nulls both columns before removing old participants.
                entity.HasOne<LoLGameParticipant>()
                    .WithMany()
                    .HasForeignKey(e => e.MvpParticipantId)
                    .HasConstraintName("FK_LoLGame_Mvp_Participant")
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<LoLGameParticipant>()
                    .WithMany()
                    .HasForeignKey(e => e.AceParticipantId)
                    .HasConstraintName("FK_LoLGame_Ace_Participant")
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<LoLGameTeam>(entity =>
            {
                entity.ToTable("LeagueOfLegendsGameTeam");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.TeamId)
                    .HasColumnName("team_id");

                entity.Property(e => e.Win)
                    .HasColumnName("win");

                entity.Property(e => e.ChampionKills)
                    .HasColumnName("champion_kills");

                entity.Property(e => e.TowerKills)
                    .HasColumnName("tower_kills");

                entity.Property(e => e.InhibitorKills)
                    .HasColumnName("inhibitor_kills");

                entity.Property(e => e.DragonKills)
                    .HasColumnName("dragon_kills");

                entity.Property(e => e.RiftHeraldKills)
                    .HasColumnName("rift_herald_kills");

                entity.Property(e => e.BaronKills)
                    .HasColumnName("baron_kills");

                entity.Property(e => e.HordeKills)
                    .HasColumnName("horde_kills");

                entity.Property(e => e.FirstBlood)
                    .HasColumnName("first_blood");

                entity.Property(e => e.FirstTower)
                    .HasColumnName("first_tower");

                entity.Property(e => e.FirstInhibitor)
                    .HasColumnName("first_inhibitor");

                entity.Property(e => e.FirstDragon)
                    .HasColumnName("first_dragon");

                entity.Property(e => e.FirstBaron)
                    .HasColumnName("first_baron");

                entity.Property(e => e.FirstRiftHerald)
                    .HasColumnName("first_rift_herald");

                entity.Property(e => e.FirstHorde)
                    .HasColumnName("first_horde");

                entity.Property(e => e.BannedChampionIds)
                    .HasColumnName("banned_champion_ids")
                    .HasMaxLength(100);

                entity.HasOne(e => e.Game)
                    .WithMany(f => f.LeagueOfLegendsGameTeams)
                    .HasForeignKey(e => e.MatchId)
                    .HasConstraintName("FK_LoL_Game_Team")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LoLQueue>(entity =>
            {
                entity.ToTable("LeagueOfLegendsQueue");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .ValueGeneratedNever()
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Map)
                    .HasColumnName("map")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Description)
                    .HasColumnName("description")
                    .HasMaxLength(200);

                entity.Property(e => e.Notes)
                    .HasColumnName("notes")
                    .HasMaxLength(500);
            });

            modelBuilder.Entity<LoLGameParticipant>(entity =>
            {
                entity.ToTable("LeagueOfLegendsGameParticipant");

                // Not persisted directly: raw Riot DTO carrier, mapped field-by-field onto LoLGameParticipantChallenge instead.
                entity.Ignore(e => e.RiotChallenges);

                // Same: Riot's rune payload is flattened onto the perk columns below.
                entity.Ignore(e => e.Perks);

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id");

                entity.Property(e => e.Puuid)
                    .HasColumnName("puuid")
                    .HasMaxLength(LoLGameParticipant.PuuidMaxLength);

                entity.Property(e => e.RiotIdTagLine)
                    .HasColumnName("riot_id_tagline")
                    .HasMaxLength(LoLGameParticipant.RiotIdTagLineMaxLength);

                entity.Property(e => e.RiotIdGameName)
                    .HasColumnName("riot_id_game_name")
                    .HasMaxLength(LoLGameParticipant.RiotIdGameNameMaxLength);

                entity.Property(e => e.ChampionId)
                    .HasColumnName("champion_id");

                entity.Property(e => e.ChampionName)
                    .HasColumnName("champion_name")
                    .HasMaxLength(150);

                entity.Property(e => e.ChampLevel)
                    .HasColumnName("champLevel");

                entity.Property(e => e.TeamId)
                    .HasColumnName("team_id");

                entity.Property(e => e.Kills)
                    .HasColumnName("kills");

                entity.Property(e => e.Deaths)
                    .HasColumnName("deaths");

                entity.Property(e => e.Assists)
                    .HasColumnName("assists");

                entity.Property(e => e.Item0)
                    .HasColumnName("item0");

                entity.Property(e => e.Item1)
                    .HasColumnName("item1");

                entity.Property(e => e.Item2)
                    .HasColumnName("item2");

                entity.Property(e => e.Item3)
                    .HasColumnName("item3");

                entity.Property(e => e.Item4)
                    .HasColumnName("item4");

                entity.Property(e => e.Item5)
                    .HasColumnName("item5");

                entity.Property(e => e.Item6)
                    .HasColumnName("item6");

                entity.Property(e => e.Win)
                    .HasColumnName("win");

                entity.Property(e => e.PerkKeystone)
                    .HasColumnName("perk_keystone");

                entity.Property(e => e.PerkPrimaryStyle)
                    .HasColumnName("perk_primary_style");

                entity.Property(e => e.PerkSubStyle)
                    .HasColumnName("perk_sub_style");

                entity.Property(e => e.PerkIds)
                    .HasColumnName("perk_ids")
                    .HasMaxLength(100);

                entity.Property(e => e.StatPerkIds)
                    .HasColumnName("stat_perk_ids")
                    .HasMaxLength(50);

                entity.HasAlternateKey(e => new { e.MatchId, e.Puuid })
                    .HasName("AK_LoLGameParticipant_MatchId_Puuid");

                // An account's games (PokeLoL looks for a run's new games by PUUID alone): the alternate key leads with
                // the match and cannot serve it.
                entity.HasIndex(e => e.Puuid)
                    .HasDatabaseName("IX_LoLGameParticipant_Puuid")
                    .IncludeProperties(e => e.MatchId);

                entity.HasOne(e => e.Player)
                    .WithMany(f => f.LeagueOfLegendsGameParticipants)
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_Player_LoL_Game_Participant")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LoLGameParticipantStat>(entity =>
            {
                entity.ToTable("LeagueOfLegendsGameParticipantStat");

                entity.Property(e => e.LoLGameParticipantId)
                    .ValueGeneratedNever()
                    .HasColumnName("lol_game_participant_id")
                    .IsRequired();

                entity.HasKey(e => e.LoLGameParticipantId);

                entity.Property(e => e.GameDurationSeconds)
                    .HasColumnName("game_duration_seconds");

                entity.Property(e => e.Kda)
                    .HasColumnName("kda");

                entity.Property(e => e.KillParticipationPercent)
                    .HasColumnName("kill_participation_percent");

                entity.Property(e => e.CreepScore)
                    .HasColumnName("creep_score");

                entity.Property(e => e.CsPerMinute)
                    .HasColumnName("cs_per_minute");

                entity.Property(e => e.GoldEarned)
                    .HasColumnName("gold_earned");

                entity.Property(e => e.GoldPerMinute)
                    .HasColumnName("gold_per_minute");

                entity.Property(e => e.DamageDealtToChampions)
                    .HasColumnName("damage_dealt_to_champions");

                entity.Property(e => e.DamagePerMinute)
                    .HasColumnName("damage_per_minute");

                entity.Property(e => e.DamageTaken)
                    .HasColumnName("damage_taken");

                entity.Property(e => e.WardsPlaced)
                    .HasColumnName("wards_placed");

                entity.Property(e => e.WardsKilled)
                    .HasColumnName("wards_killed");

                entity.Property(e => e.PhysicalDamageToChampions)
                    .HasColumnName("physical_damage_to_champions");

                entity.Property(e => e.MagicDamageToChampions)
                    .HasColumnName("magic_damage_to_champions");

                entity.Property(e => e.TrueDamageToChampions)
                    .HasColumnName("true_damage_to_champions");

                entity.Property(e => e.TimeCcOthersSeconds)
                    .HasColumnName("time_cc_others_seconds");

                entity.Property(e => e.Rating)
                    .HasColumnName("rating");

                entity.Property(e => e.CombatScore)
                    .HasColumnName("combat_score");

                entity.Property(e => e.ImpactScore)
                    .HasColumnName("impact_score");

                entity.Property(e => e.LaneScore)
                    .HasColumnName("lane_score");

                entity.Property(e => e.EconomyScore)
                    .HasColumnName("economy_score");

                entity.Property(e => e.MacroScore)
                    .HasColumnName("macro_score");

                entity.Property(e => e.ComputedOn)
                    .HasColumnName("computed_on");

                entity.HasOne(e => e.Participant)
                    .WithOne(p => p.Stats)
                    .HasForeignKey<LoLGameParticipantStat>(e => e.LoLGameParticipantId)
                    .HasConstraintName("FK_LoL_Game_Participant_Stat")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<PokelolRun>(entity =>
            {
                entity.ToTable("PokelolRun");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id")
                    .IsRequired();

                entity.Property(e => e.Number)
                    .HasColumnName("number");

                entity.Property(e => e.Mode)
                    .HasColumnName("mode")
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(e => e.Status)
                    .HasColumnName("status")
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(e => e.Survived)
                    .HasColumnName("survived");

                entity.Property(e => e.AverageAbsoluteLp)
                    .HasColumnName("average_absolute_lp");

                entity.Property(e => e.CreatedOn)
                    .HasColumnName("created_on");

                entity.Property(e => e.StartedOn)
                    .HasColumnName("started_on");

                entity.Property(e => e.EndedOn)
                    .HasColumnName("ended_on");

                entity.Property(e => e.UpdatedOn)
                    .HasColumnName("updated_on");

                entity.Property(e => e.State)
                    .HasColumnName("state")
                    .IsRequired();

                entity.Property(e => e.UndoState)
                    .HasColumnName("undo_state");

                entity.Property(e => e.LastSyncOn)
                    .HasColumnName("last_sync_on");

                entity.Property(e => e.SyncMessage)
                    .HasColumnName("sync_message")
                    .HasMaxLength(200);

                entity.Property(e => e.RowVersion)
                    .HasColumnName("row_version")
                    .IsRowVersion();

                entity.HasIndex(e => new { e.PlayerId, e.Number })
                    .IsUnique()
                    .HasDatabaseName("IX_PokelolRun_Player_Number");

                entity.HasIndex(e => e.Status)
                    .HasDatabaseName("IX_PokelolRun_Status");

                entity.HasOne(e => e.Player)
                    .WithMany()
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_Player_Pokelol_Run")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<PokelolProfile>(entity =>
            {
                entity.ToTable("PokelolProfile");

                entity.Property(e => e.PlayerId)
                    .ValueGeneratedNever()
                    .HasColumnName("player_id")
                    .IsRequired();

                entity.HasKey(e => e.PlayerId);

                entity.Property(e => e.OwnedSkins)
                    .HasColumnName("owned_skins");

                entity.Property(e => e.OwnedSkinsPuuid)
                    .HasColumnName("owned_skins_puuid")
                    .HasMaxLength(150);

                entity.Property(e => e.OwnedSkinsUpdatedOn)
                    .HasColumnName("owned_skins_updated_on");

                entity.Property(e => e.OwnedChampions)
                    .HasColumnName("owned_champions");

                entity.Property(e => e.DefaultRules)
                    .HasColumnName("default_rules");

                entity.HasOne(e => e.Player)
                    .WithOne()
                    .HasForeignKey<PokelolProfile>(e => e.PlayerId)
                    .HasConstraintName("FK_Player_Pokelol_Profile")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<PokelolTrade>(entity =>
            {
                entity.ToTable("PokelolTrade");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.FromRunId)
                    .HasColumnName("from_run_id")
                    .IsRequired();

                entity.Property(e => e.ToRunId)
                    .HasColumnName("to_run_id")
                    .IsRequired();

                entity.Property(e => e.FromUid)
                    .HasColumnName("from_uid")
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(e => e.ToUid)
                    .HasColumnName("to_uid")
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(e => e.FromGold)
                    .HasColumnName("from_gold");

                entity.Property(e => e.ToGold)
                    .HasColumnName("to_gold");

                entity.Property(e => e.Status)
                    .HasColumnName("status")
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(e => e.CreatedOn)
                    .HasColumnName("created_on");

                entity.Property(e => e.ResolvedOn)
                    .HasColumnName("resolved_on");

                entity.HasIndex(e => new { e.FromRunId, e.Status })
                    .HasDatabaseName("IX_PokelolTrade_From_Status");

                entity.HasIndex(e => new { e.ToRunId, e.Status })
                    .HasDatabaseName("IX_PokelolTrade_To_Status");

                entity.HasOne(e => e.FromRun)
                    .WithMany()
                    .HasForeignKey(e => e.FromRunId)
                    .HasConstraintName("FK_Pokelol_Run_Trade")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LoLGameClientRankReport>(entity =>
            {
                entity.ToTable("LeagueOfLegendsGameClientRankReport");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.MatchId).HasColumnName("match_id").IsRequired().HasMaxLength(100);
                entity.Property(e => e.Puuid).HasColumnName("puuid").IsRequired().HasMaxLength(150);
                entity.Property(e => e.PlayerId).HasColumnName("player_id");
                entity.Property(e => e.ReportedByPlayerId).HasColumnName("reported_by_player_id");
                entity.Property(e => e.QueueType).HasColumnName("queue_type").IsRequired().HasMaxLength(50);
                entity.Property(e => e.TierBefore).HasColumnName("tier_before").IsRequired().HasMaxLength(50);
                entity.Property(e => e.RankBefore).HasColumnName("rank_before").IsRequired().HasMaxLength(10);
                entity.Property(e => e.LeaguePointsBefore).HasColumnName("league_points_before");
                entity.Property(e => e.WinsBefore).HasColumnName("wins_before");
                entity.Property(e => e.LossesBefore).HasColumnName("losses_before");
                entity.Property(e => e.TierAfter).HasColumnName("tier_after").IsRequired().HasMaxLength(50);
                entity.Property(e => e.RankAfter).HasColumnName("rank_after").IsRequired().HasMaxLength(10);
                entity.Property(e => e.LeaguePointsAfter).HasColumnName("league_points_after");
                entity.Property(e => e.WinsAfter).HasColumnName("wins_after");
                entity.Property(e => e.LossesAfter).HasColumnName("losses_after");
                entity.Property(e => e.ReportedOn).HasColumnName("reported_on");

                // One reading per account per game: a second report replaces the first.
                entity.HasIndex(e => new { e.MatchId, e.Puuid })
                    .IsUnique()
                    .HasDatabaseName("IX_LoL_Game_Client_Rank_Report_Match_Puuid");

                // Deliberately no foreign key to the game: the report may arrive before match-v5 serves it,
                // and must outlive the participant rows a match resync deletes and recreates.
                entity.HasOne(e => e.Player)
                    .WithMany()
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_LoL_Game_Client_Rank_Report_Player")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LoLGameCoachReport>(entity =>
            {
                entity.ToTable("LeagueOfLegendsGameCoachReport");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Puuid)
                    .HasColumnName("puuid")
                    .IsRequired()
                    .HasMaxLength(150);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id");

                entity.Property(e => e.PromptVersion)
                    .HasColumnName("prompt_version");

                entity.Property(e => e.ModelName)
                    .HasColumnName("model_name")
                    .HasMaxLength(100);

                entity.Property(e => e.Summary)
                    .HasColumnName("summary")
                    .HasMaxLength(2000);

                entity.Property(e => e.Rating)
                    .HasColumnName("rating");

                entity.Property(e => e.ContentJson)
                    .HasColumnName("content_json");

                entity.Property(e => e.GeneratedOn)
                    .HasColumnName("generated_on");

                // One report per player per game. This is what makes the table a cache rather than a log:
                // asking twice for the same analysis serves the stored one instead of paying for it again.
                entity.HasIndex(e => new { e.MatchId, e.Puuid })
                    .IsUnique()
                    .HasDatabaseName("IX_LoL_Game_Coach_Report_Match_Puuid");

                entity.HasOne(e => e.Game)
                    .WithMany()
                    .HasForeignKey(e => e.MatchId)
                    .HasConstraintName("FK_LoL_Game_Coach_Report_Game")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Player)
                    .WithMany()
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_LoL_Game_Coach_Report_Player")
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<LoLGameParticipantChallenge>(entity =>
            {
                entity.ToTable("LeagueOfLegendsGameParticipantChallenge");

                entity.Property(e => e.LoLGameParticipantId)
                    .ValueGeneratedNever()
                    .HasColumnName("lol_game_participant_id")
                    .IsRequired();

                entity.HasKey(e => e.LoLGameParticipantId);

                entity.Property(e => e.OneTwoAssistStreakCount).HasColumnName("one_two_assist_streak_count");
                entity.Property(e => e.BaronBuffGoldAdvantageOverThreshold).HasColumnName("baron_buff_gold_advantage_over_threshold");
                entity.Property(e => e.ControlWardTimeCoverageInRiverOrEnemyHalf).HasColumnName("control_ward_time_coverage_in_river_or_enemy_half");
                entity.Property(e => e.EarliestBaron).HasColumnName("earliest_baron");
                entity.Property(e => e.EarliestDragonTakedown).HasColumnName("earliest_dragon_takedown");
                entity.Property(e => e.EarliestElderDragon).HasColumnName("earliest_elder_dragon");
                entity.Property(e => e.EarlyLaningPhaseGoldExpAdvantage).HasColumnName("early_laning_phase_gold_exp_advantage");
                entity.Property(e => e.FasterSupportQuestCompletion).HasColumnName("faster_support_quest_completion");
                entity.Property(e => e.FastestLegendary).HasColumnName("fastest_legendary");
                entity.Property(e => e.HadAfkTeammate).HasColumnName("had_afk_teammate");
                entity.Property(e => e.HighestChampionDamage).HasColumnName("highest_champion_damage");
                entity.Property(e => e.HighestCrowdControlScore).HasColumnName("highest_crowd_control_score");
                entity.Property(e => e.HighestWardKills).HasColumnName("highest_ward_kills");
                entity.Property(e => e.JunglerKillsEarlyJungle).HasColumnName("jungler_kills_early_jungle");
                entity.Property(e => e.KillsOnLanersEarlyJungleAsJungler).HasColumnName("kills_on_laners_early_jungle_as_jungler");
                entity.Property(e => e.LaningPhaseGoldExpAdvantage).HasColumnName("laning_phase_gold_exp_advantage");
                entity.Property(e => e.LegendaryCount).HasColumnName("legendary_count");
                entity.Property(e => e.MaxCsAdvantageOnLaneOpponent).HasColumnName("max_cs_advantage_on_lane_opponent");
                entity.Property(e => e.MaxLevelLeadLaneOpponent).HasColumnName("max_level_lead_lane_opponent");
                entity.Property(e => e.MostWardsDestroyedOneSweeper).HasColumnName("most_wards_destroyed_one_sweeper");
                entity.Property(e => e.MythicItemUsed).HasColumnName("mythic_item_used");
                entity.Property(e => e.PlayedChampSelectPosition).HasColumnName("played_champ_select_position");
                entity.Property(e => e.SoloTurretsLategame).HasColumnName("solo_turrets_lategame");
                entity.Property(e => e.TakedownsFirst25Minutes).HasColumnName("takedowns_first_25_minutes");
                entity.Property(e => e.TeleportTakedowns).HasColumnName("teleport_takedowns");
                entity.Property(e => e.ThirdInhibitorDestroyedTime).HasColumnName("third_inhibitor_destroyed_time");
                entity.Property(e => e.ThreeWardsOneSweeperCount).HasColumnName("three_wards_one_sweeper_count");
                entity.Property(e => e.VisionScoreAdvantageLaneOpponent).HasColumnName("vision_score_advantage_lane_opponent");
                entity.Property(e => e.InfernalScalePickup).HasColumnName("infernal_scale_pickup");
                entity.Property(e => e.FistBumpParticipation).HasColumnName("fist_bump_participation");
                entity.Property(e => e.VoidMonsterKill).HasColumnName("void_monster_kill");
                entity.Property(e => e.AbilityUses).HasColumnName("ability_uses");
                entity.Property(e => e.AcesBefore15Minutes).HasColumnName("aces_before_15_minutes");
                entity.Property(e => e.AlliedJungleMonsterKills).HasColumnName("allied_jungle_monster_kills");
                entity.Property(e => e.BaronTakedowns).HasColumnName("baron_takedowns");
                entity.Property(e => e.BlastConeOppositeOpponentCount).HasColumnName("blast_cone_opposite_opponent_count");
                entity.Property(e => e.BountyGold).HasColumnName("bounty_gold");
                entity.Property(e => e.BuffsStolen).HasColumnName("buffs_stolen");
                entity.Property(e => e.CompleteSupportQuestInTime).HasColumnName("complete_support_quest_in_time");
                entity.Property(e => e.ControlWardsPlaced).HasColumnName("control_wards_placed");
                entity.Property(e => e.DamagePerMinute).HasColumnName("damage_per_minute");
                entity.Property(e => e.DamageTakenOnTeamPercentage).HasColumnName("damage_taken_on_team_percentage");
                entity.Property(e => e.DancedWithRiftHerald).HasColumnName("danced_with_rift_herald");
                entity.Property(e => e.DeathsByEnemyChamps).HasColumnName("deaths_by_enemy_champs");
                entity.Property(e => e.DodgeSkillShotsSmallWindow).HasColumnName("dodge_skill_shots_small_window");
                entity.Property(e => e.DoubleAces).HasColumnName("double_aces");
                entity.Property(e => e.DragonTakedowns).HasColumnName("dragon_takedowns");
                entity.Property(e => e.EffectiveHealAndShielding).HasColumnName("effective_heal_and_shielding");
                entity.Property(e => e.ElderDragonKillsWithOpposingSoul).HasColumnName("elder_dragon_kills_with_opposing_soul");
                entity.Property(e => e.ElderDragonMultikills).HasColumnName("elder_dragon_multikills");
                entity.Property(e => e.EnemyChampionImmobilizations).HasColumnName("enemy_champion_immobilizations");
                entity.Property(e => e.EnemyJungleMonsterKills).HasColumnName("enemy_jungle_monster_kills");
                entity.Property(e => e.EpicMonsterKillsNearEnemyJungler).HasColumnName("epic_monster_kills_near_enemy_jungler");
                entity.Property(e => e.EpicMonsterKillsWithin30SecondsOfSpawn).HasColumnName("epic_monster_kills_within_30_seconds_of_spawn");
                entity.Property(e => e.EpicMonsterSteals).HasColumnName("epic_monster_steals");
                entity.Property(e => e.EpicMonsterStolenWithoutSmite).HasColumnName("epic_monster_stolen_without_smite");
                entity.Property(e => e.FlawlessAces).HasColumnName("flawless_aces");
                entity.Property(e => e.FullTeamTakedown).HasColumnName("full_team_takedown");
                entity.Property(e => e.GameLength).HasColumnName("game_length");
                entity.Property(e => e.GoldPerMinute).HasColumnName("gold_per_minute");
                entity.Property(e => e.HadOpenNexus).HasColumnName("had_open_nexus");
                entity.Property(e => e.ImmobilizeAndKillWithAlly).HasColumnName("immobilize_and_kill_with_ally");
                entity.Property(e => e.JungleCsBefore10Minutes).HasColumnName("jungle_cs_before_10_minutes");
                entity.Property(e => e.JunglerTakedownsNearDamagedEpicMonster).HasColumnName("jungler_takedowns_near_damaged_epic_monster");
                entity.Property(e => e.Kda).HasColumnName("kda");
                entity.Property(e => e.KillAfterHiddenWithAlly).HasColumnName("kill_after_hidden_with_ally");
                entity.Property(e => e.KillParticipation).HasColumnName("kill_participation");
                entity.Property(e => e.KillsNearEnemyTurret).HasColumnName("kills_near_enemy_turret");
                entity.Property(e => e.KillsOnOtherLanesEarlyJungleAsLaner).HasColumnName("kills_on_other_lanes_early_jungle_as_laner");
                entity.Property(e => e.KillsUnderOwnTurret).HasColumnName("kills_under_own_turret");
                entity.Property(e => e.KillsWithHelpFromEpicMonster).HasColumnName("kills_with_help_from_epic_monster");
                entity.Property(e => e.KnockEnemyIntoTeamAndKill).HasColumnName("knock_enemy_into_team_and_kill");
                entity.Property(e => e.KTurretsDestroyedBeforePlatesFall).HasColumnName("k_turrets_destroyed_before_plates_fall");
                entity.Property(e => e.LandSkillShotsEarlyGame).HasColumnName("land_skill_shots_early_game");
                entity.Property(e => e.LaneMinionsFirst10Minutes).HasColumnName("lane_minions_first_10_minutes");
                entity.Property(e => e.LostAnInhibitor).HasColumnName("lost_an_inhibitor");
                entity.Property(e => e.MaxKillDeficit).HasColumnName("max_kill_deficit");
                entity.Property(e => e.MejaisFullStackInTime).HasColumnName("mejais_full_stack_in_time");
                entity.Property(e => e.MoreEnemyJungleThanOpponent).HasColumnName("more_enemy_jungle_than_opponent");
                entity.Property(e => e.MultiKillOneSpell).HasColumnName("multi_kill_one_spell");
                entity.Property(e => e.Multikills).HasColumnName("multikills");
                entity.Property(e => e.MultikillsAfterAggressiveFlash).HasColumnName("multikills_after_aggressive_flash");
                entity.Property(e => e.MultiTurretRiftHeraldCount).HasColumnName("multi_turret_rift_herald_count");
                entity.Property(e => e.OuterTurretExecutesBefore10Minutes).HasColumnName("outer_turret_executes_before_10_minutes");
                entity.Property(e => e.OutnumberedKills).HasColumnName("outnumbered_kills");
                entity.Property(e => e.OutnumberedNexusKill).HasColumnName("outnumbered_nexus_kill");
                entity.Property(e => e.PerfectDragonSoulsTaken).HasColumnName("perfect_dragon_souls_taken");
                entity.Property(e => e.PerfectGame).HasColumnName("perfect_game");
                entity.Property(e => e.PickKillWithAlly).HasColumnName("pick_kill_with_ally");
                entity.Property(e => e.PoroExplosions).HasColumnName("poro_explosions");
                entity.Property(e => e.QuickCleanse).HasColumnName("quick_cleanse");
                entity.Property(e => e.QuickFirstTurret).HasColumnName("quick_first_turret");
                entity.Property(e => e.RiftHeraldTakedowns).HasColumnName("rift_herald_takedowns");
                entity.Property(e => e.SaveAllyFromDeath).HasColumnName("save_ally_from_death");
                entity.Property(e => e.ScuttleCrabKills).HasColumnName("scuttle_crab_kills");
                entity.Property(e => e.SkillshotsDodged).HasColumnName("skillshots_dodged");
                entity.Property(e => e.SkillshotsHit).HasColumnName("skillshots_hit");
                entity.Property(e => e.SnowballsHit).HasColumnName("snowballs_hit");
                entity.Property(e => e.SoloBaronKills).HasColumnName("solo_baron_kills");
                entity.Property(e => e.SoloKills).HasColumnName("solo_kills");
                entity.Property(e => e.StealthWardsPlaced).HasColumnName("stealth_wards_placed");
                entity.Property(e => e.SurvivedSingleDigitHpCount).HasColumnName("survived_single_digit_hp_count");
                entity.Property(e => e.SurvivedThreeImmobilizesInFight).HasColumnName("survived_three_immobilizes_in_fight");
                entity.Property(e => e.TakedownOnFirstTurret).HasColumnName("takedown_on_first_turret");
                entity.Property(e => e.Takedowns).HasColumnName("takedowns");
                entity.Property(e => e.TakedownsAfterGainingLevelAdvantage).HasColumnName("takedowns_after_gaining_level_advantage");
                entity.Property(e => e.TakedownsBeforeJungleMinionSpawn).HasColumnName("takedowns_before_jungle_minion_spawn");
                entity.Property(e => e.TakedownsInEnemyFountain).HasColumnName("takedowns_in_enemy_fountain");
                entity.Property(e => e.TeamBaronKills).HasColumnName("team_baron_kills");
                entity.Property(e => e.TeamDamagePercentage).HasColumnName("team_damage_percentage");
                entity.Property(e => e.TeamElderDragonKills).HasColumnName("team_elder_dragon_kills");
                entity.Property(e => e.TeamRiftHeraldKills).HasColumnName("team_rift_herald_kills");
                entity.Property(e => e.TookLargeDamageSurvived).HasColumnName("took_large_damage_survived");
                entity.Property(e => e.TurretPlatesTaken).HasColumnName("turret_plates_taken");
                entity.Property(e => e.TurretsTakenWithRiftHerald).HasColumnName("turrets_taken_with_rift_herald");
                entity.Property(e => e.TurretTakedowns).HasColumnName("turret_takedowns");
                entity.Property(e => e.TwentyMinionsIn3SecondsCount).HasColumnName("twenty_minions_in_3_seconds_count");
                entity.Property(e => e.UnseenRecalls).HasColumnName("unseen_recalls");
                entity.Property(e => e.VisionScorePerMinute).HasColumnName("vision_score_per_minute");
                entity.Property(e => e.WardsGuarded).HasColumnName("wards_guarded");
                entity.Property(e => e.WardTakedowns).HasColumnName("ward_takedowns");
                entity.Property(e => e.WardTakedownsBefore20M).HasColumnName("ward_takedowns_before_20m");

                entity.HasOne(e => e.Participant)
                    .WithOne(p => p.Challenges)
                    .HasForeignKey<LoLGameParticipantChallenge>(e => e.LoLGameParticipantId)
                    .HasConstraintName("FK_LoL_Game_Participant_Challenge")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LoLGameParticipantRankChange>(entity =>
            {
                entity.ToTable("LeagueOfLegendsGameParticipantRankChange");

                entity.Property(e => e.LoLGameParticipantId)
                    .ValueGeneratedNever()
                    .HasColumnName("lol_game_participant_id")
                    .IsRequired();

                entity.HasKey(e => e.LoLGameParticipantId);

                entity.Property(e => e.LeaguePointsChange)
                    .HasColumnName("league_points_change");

                entity.Property(e => e.TierBefore)
                    .HasColumnName("tier_before")
                    .HasMaxLength(20);

                entity.Property(e => e.RankBefore)
                    .HasColumnName("rank_before")
                    .HasMaxLength(10);

                entity.Property(e => e.LeaguePointsBefore)
                    .HasColumnName("league_points_before");

                entity.Property(e => e.TierAfter)
                    .HasColumnName("tier_after")
                    .HasMaxLength(20);

                entity.Property(e => e.RankAfter)
                    .HasColumnName("rank_after")
                    .HasMaxLength(10);

                entity.Property(e => e.LeaguePointsAfter)
                    .HasColumnName("league_points_after");

                entity.Property(e => e.ComputedOn)
                    .HasColumnName("computed_on");

                entity.HasOne(e => e.Participant)
                    .WithOne(p => p.RankChange)
                    .HasForeignKey<LoLGameParticipantRankChange>(e => e.LoLGameParticipantId)
                    .HasConstraintName("FK_LoL_Game_Participant_Rank_Change")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LoLGameTimelineFrame>(entity =>
            {
                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.ToTable("LeagueOfLegendsGameTimelineFrame");

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id");

                entity.Property(e => e.Timestamp)
                    .HasColumnName("timestamp");

                entity.HasOne(e => e.Game)
                    .WithMany(f => f.LoLGameTimelineFrames)
                    .HasForeignKey(e => e.MatchId)
                    .HasConstraintName("FK_LoL_Game_Frame")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LoLGameTimelineFrameParticipant>(entity =>
            {
                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.ToTable("LeagueOfLegendsGameTimelineFrameParticipant");

                entity.Property(e => e.LoLGameTimelineFrameId)
                    .HasColumnName("timeline_frame_id");

                entity.Property(e => e.CurrentGold)
                    .HasColumnName("current_gold");

                entity.Property(e => e.GoldPerSecond)
                    .HasColumnName("gold_per_second");

                entity.Property(e => e.JungleMinionsKilled)
                    .HasColumnName("jungle_minions_killed");

                entity.Property(e => e.Level)
                    .HasColumnName("level");

                entity.Property(e => e.MinionsKilled)
                    .HasColumnName("minions_killed");

                entity.Property(e => e.ParticipantId)
                    .HasColumnName("participantId");

                entity.Property(e => e.ParticipantPUUID)
                    .HasColumnName("participantPuuid");

                entity.Property(e => e.PositionX)
                    .HasColumnName("position_x");

                entity.Property(e => e.PositionY)
                    .HasColumnName("position_y");

                entity.Property(e => e.TimeEnemySpentControlled)
                    .HasColumnName("time_enemy_spent_controlled");

                entity.Property(e => e.TotalGold)
                    .HasColumnName("total_gold");

                entity.Property(e => e.Xp)
                    .HasColumnName("xp");

                entity.Property(e => e.MagicDamageDone)
                    .HasColumnName("magic_damage_done");

                entity.Property(e => e.MagicDamageDoneToChampions)
                    .HasColumnName("magic_damage_done_to_champions");

                entity.Property(e => e.MagicDamageTaken)
                    .HasColumnName("magic_damage_taken");

                entity.Property(e => e.PhysicalDamageDone)
                    .HasColumnName("physical_damage_done");

                entity.Property(e => e.PhysicalDamageDoneToChampions)
                    .HasColumnName("physical_damage_done_to_champions");

                entity.Property(e => e.PhysicalDamageTaken)
                    .HasColumnName("physical_damage_taken");

                entity.Property(e => e.TotalDamageDone)
                    .HasColumnName("total_damage_done");

                entity.Property(e => e.TotalDamageDoneToChampions)
                    .HasColumnName("total_damage_done_to_champions");

                entity.Property(e => e.TotalDamageTaken)
                    .HasColumnName("total_damage_taken");

                entity.Property(e => e.TrueDamageDone)
                    .HasColumnName("true_damage_done");

                entity.Property(e => e.TrueDamageDoneToChampions)
                    .HasColumnName("true_damage_done_to_champions");

                entity.Property(e => e.TrueDamageTaken)
                    .HasColumnName("true_damage_taken");

                entity.Property(e => e.AbilityHaste)
                    .HasColumnName("ability_haste");

                entity.Property(e => e.AbilityPower)
                    .HasColumnName("ability_power");

                entity.Property(e => e.Armor)
                    .HasColumnName("armor");

                entity.Property(e => e.ArmorPen)
                    .HasColumnName("armor_pen");

                entity.Property(e => e.ArmorPenPercent)
                    .HasColumnName("armor_pen_percent");

                entity.Property(e => e.AttackDamage)
                    .HasColumnName("attack_damage");

                entity.Property(e => e.AttackSpeed)
                    .HasColumnName("attack_speed");

                entity.Property(e => e.BonusArmorPenPercent)
                    .HasColumnName("bonus_armor_pen_percent");

                entity.Property(e => e.BonusMagicPenPercent)
                    .HasColumnName("bonus_magic_pen_percent");

                entity.Property(e => e.CcReduction)
                    .HasColumnName("cc_reduction");

                entity.Property(e => e.CooldownReduction)
                    .HasColumnName("cooldown_reduction");

                entity.Property(e => e.Health)
                    .HasColumnName("health");

                entity.Property(e => e.HealthMax)
                    .HasColumnName("health_max");

                entity.Property(e => e.HealthRegen)
                    .HasColumnName("health_regen");

                entity.Property(e => e.Lifesteal)
                    .HasColumnName("lifesteal");

                entity.Property(e => e.MagicPen)
                    .HasColumnName("magic_pen");

                entity.Property(e => e.MagicPenPercent)
                    .HasColumnName("magic_pen_percent");

                entity.Property(e => e.MagicResist)
                    .HasColumnName("magic_resist");

                entity.Property(e => e.MovementSpeed)
                    .HasColumnName("movement_speed");

                entity.Property(e => e.Omnivamp)
                    .HasColumnName("omnivamp");

                entity.Property(e => e.PhysicalVamp)
                    .HasColumnName("physical_vamp");

                entity.Property(e => e.Power)
                    .HasColumnName("power");

                entity.Property(e => e.PowerMax)
                    .HasColumnName("power_max");

                entity.Property(e => e.PowerRegen)
                    .HasColumnName("power_regen");

                entity.Property(e => e.SpellVamp)
                    .HasColumnName("spell_vamp");

                entity.HasOne(e => e.TimelineFrame)
                    .WithMany(f => f.LoLGameTimelineFrameParticipants)
                    .HasForeignKey(e => e.LoLGameTimelineFrameId)
                    .HasConstraintName("FK_LoL_Game_Frame_Participant")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LoLGameTimelineEvent>(entity =>
            {
                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.ToTable("LeagueOfLegendsGameTimelineEvent");

                entity.Property(e => e.LoLGameTimelineFrameId)
                    .HasColumnName("timeline_frame_id");

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .HasMaxLength(LoLGame.MatchIdMaxLength);

                entity.Property(e => e.Timestamp)
                    .HasColumnName("timestamp");

                entity.Property(e => e.RealTimestamp)
                    .HasColumnName("real_timestamp");

                entity.Property(e => e.EventType)
                    .HasColumnName("event_type")
                    .HasMaxLength(LoLGameTimelineEvent.TypeMaxLength);

                entity.Property(e => e.ParticipantId)
                    .HasColumnName("participant_id");

                entity.Property(e => e.ParticipantPUUID)
                    .HasColumnName("participant_puuid")
                    .HasMaxLength(LoLGameTimelineEvent.PuuidMaxLength);

                entity.Property(e => e.KillerId)
                    .HasColumnName("killer_id");

                entity.Property(e => e.KillerPUUID)
                    .HasColumnName("killer_puuid")
                    .HasMaxLength(LoLGameTimelineEvent.PuuidMaxLength);

                entity.Property(e => e.VictimId)
                    .HasColumnName("victim_id");

                entity.Property(e => e.VictimPUUID)
                    .HasColumnName("victim_puuid")
                    .HasMaxLength(LoLGameTimelineEvent.PuuidMaxLength);

                entity.Property(e => e.KillerTeamId)
                    .HasColumnName("killer_team_id");

                entity.Property(e => e.TeamId)
                    .HasColumnName("team_id");

                entity.Property(e => e.Bounty)
                    .HasColumnName("bounty");

                entity.Property(e => e.ShutdownBounty)
                    .HasColumnName("shutdown_bounty");

                entity.Property(e => e.KillStreakLength)
                    .HasColumnName("kill_streak_length");

                entity.Property(e => e.MultiKillLength)
                    .HasColumnName("multi_kill_length");

                entity.Property(e => e.KillType)
                    .HasColumnName("kill_type")
                    .HasMaxLength(LoLGameTimelineEvent.TypeMaxLength);

                entity.Property(e => e.ItemId)
                    .HasColumnName("item_id");

                entity.Property(e => e.BeforeId)
                    .HasColumnName("before_id");

                entity.Property(e => e.AfterId)
                    .HasColumnName("after_id");

                entity.Property(e => e.GoldGain)
                    .HasColumnName("gold_gain");

                entity.Property(e => e.SkillSlot)
                    .HasColumnName("skill_slot");

                entity.Property(e => e.LevelUpType)
                    .HasColumnName("level_up_type")
                    .HasMaxLength(LoLGameTimelineEvent.TypeMaxLength);

                entity.Property(e => e.Level)
                    .HasColumnName("level");

                entity.Property(e => e.WardType)
                    .HasColumnName("ward_type")
                    .HasMaxLength(LoLGameTimelineEvent.TypeMaxLength);

                entity.Property(e => e.CreatorId)
                    .HasColumnName("creator_id");

                entity.Property(e => e.CreatorPUUID)
                    .HasColumnName("creator_puuid")
                    .HasMaxLength(LoLGameTimelineEvent.PuuidMaxLength);

                entity.Property(e => e.BuildingType)
                    .HasColumnName("building_type")
                    .HasMaxLength(LoLGameTimelineEvent.TypeMaxLength);

                entity.Property(e => e.TowerType)
                    .HasColumnName("tower_type")
                    .HasMaxLength(LoLGameTimelineEvent.TypeMaxLength);

                entity.Property(e => e.LaneType)
                    .HasColumnName("lane_type")
                    .HasMaxLength(LoLGameTimelineEvent.TypeMaxLength);

                entity.Property(e => e.MonsterType)
                    .HasColumnName("monster_type")
                    .HasMaxLength(LoLGameTimelineEvent.TypeMaxLength);

                entity.Property(e => e.MonsterSubType)
                    .HasColumnName("monster_sub_type")
                    .HasMaxLength(LoLGameTimelineEvent.TypeMaxLength);

                entity.Property(e => e.TransformType)
                    .HasColumnName("transform_type")
                    .HasMaxLength(LoLGameTimelineEvent.TypeMaxLength);

                entity.Property(e => e.DragonSoulType)
                    .HasColumnName("dragon_soul_type")
                    .HasMaxLength(LoLGameTimelineEvent.TypeMaxLength);

                entity.Property(e => e.PositionX)
                    .HasColumnName("position_x");

                entity.Property(e => e.PositionY)
                    .HasColumnName("position_y");

                entity.HasOne(e => e.TimelineFrame)
                    .WithMany(f => f.LoLGameTimelineEvents)
                    .HasForeignKey(e => e.LoLGameTimelineFrameId)
                    .HasConstraintName("FK_LoL_Game_Frame_Event")
                    .OnDelete(DeleteBehavior.Cascade);

                // Restrict (not Cascade): LoLGame already cascades to LoLGameTimelineEvent via
                // LoLGameTimelineFrame above, SQL Server refuses a second cascade path through
                // LoLGameParticipant. The handler deletes/commits old frames+events before touching
                // participants, so Restrict never blocks the normal sync flow.
                entity.HasOne(e => e.Participant)
                    .WithMany()
                    .HasForeignKey(e => new { e.MatchId, e.ParticipantPUUID })
                    .HasPrincipalKey(p => new { p.MatchId, p.Puuid })
                    .HasConstraintName("FK_LoL_Event_Participant")
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Killer)
                    .WithMany()
                    .HasForeignKey(e => new { e.MatchId, e.KillerPUUID })
                    .HasPrincipalKey(p => new { p.MatchId, p.Puuid })
                    .HasConstraintName("FK_LoL_Event_Killer")
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Victim)
                    .WithMany()
                    .HasForeignKey(e => new { e.MatchId, e.VictimPUUID })
                    .HasPrincipalKey(p => new { p.MatchId, p.Puuid })
                    .HasConstraintName("FK_LoL_Event_Victim")
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Creator)
                    .WithMany()
                    .HasForeignKey(e => new { e.MatchId, e.CreatorPUUID })
                    .HasPrincipalKey(p => new { p.MatchId, p.Puuid })
                    .HasConstraintName("FK_LoL_Event_Creator")
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<LoLGameTimelineEventAssist>(entity =>
            {
                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.ToTable("LeagueOfLegendsGameTimelineEventAssist");

                entity.Property(e => e.LoLGameTimelineEventId)
                    .HasColumnName("timeline_event_id");

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .HasMaxLength(LoLGame.MatchIdMaxLength);

                entity.Property(e => e.ParticipantId)
                    .HasColumnName("participant_id");

                entity.Property(e => e.ParticipantPUUID)
                    .HasColumnName("participant_puuid")
                    .HasMaxLength(LoLGameTimelineEvent.PuuidMaxLength);

                entity.HasOne(e => e.Event)
                    .WithMany(f => f.LoLGameTimelineEventAssists)
                    .HasForeignKey(e => e.LoLGameTimelineEventId)
                    .HasConstraintName("FK_LoL_Game_Event_Assist")
                    .OnDelete(DeleteBehavior.Cascade);

                // Restrict for the same multiple-cascade-paths reason as LoLGameTimelineEvent's participant links.
                entity.HasOne(e => e.Participant)
                    .WithMany()
                    .HasForeignKey(e => new { e.MatchId, e.ParticipantPUUID })
                    .HasPrincipalKey(p => new { p.MatchId, p.Puuid })
                    .HasConstraintName("FK_LoL_EventAssist_Participant")
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<ValGame>(entity =>
            {
                entity.ToTable("ValorantGame");

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.HasKey(e => e.MatchId);

                entity.Property(e => e.MapId)
                    .HasColumnName("map_id")
                    .HasMaxLength(100);

                entity.Property(e => e.MapName)
                    .HasColumnName("map_name")
                    .HasMaxLength(100);

                entity.Property(e => e.GameVersion)
                    .HasColumnName("game_version")
                    .HasMaxLength(100);

                entity.Property(e => e.Region)
                    .HasColumnName("region")
                    .HasMaxLength(20);

                entity.Property(e => e.Cluster)
                    .HasColumnName("cluster")
                    .HasMaxLength(50);

                entity.Property(e => e.Platform)
                    .HasColumnName("platform")
                    .HasMaxLength(20);

                entity.Property(e => e.QueueId)
                    .HasColumnName("queue_id")
                    .HasMaxLength(50);

                entity.Property(e => e.QueueName)
                    .HasColumnName("queue_name")
                    .HasMaxLength(100);

                entity.Property(e => e.QueueModeType)
                    .HasColumnName("queue_mode_type")
                    .HasMaxLength(50);

                entity.Property(e => e.SeasonId)
                    .HasColumnName("season_id")
                    .HasMaxLength(100);

                entity.Property(e => e.SeasonShort)
                    .HasColumnName("season_short")
                    .HasMaxLength(20);

                entity.Property(e => e.RetrievedOn)
                    .HasColumnName("retrieved_on")
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                entity.Property(e => e.GameStart)
                    .HasColumnName("game_start")
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                entity.Property(e => e.GameLengthMs)
                    .HasColumnName("game_length_ms");

                entity.Property(e => e.GameEnd)
                    .HasColumnName("game_end")
                    .HasDefaultValue(new DateTime(1999, 5, 21, 00, 00, 00));

                // No database default: EF leaves out of the INSERT a value equal to the CLR default (false), so a
                // match HenrikDev reports as unfinished was stored as completed.
                entity.Property(e => e.IsCompleted)
                    .HasColumnName("is_completed");

                entity.Property(e => e.IsRemake)
                    .HasColumnName("is_remake")
                    .HasDefaultValue(false);

                entity.Property(e => e.WinningTeamId)
                    .HasColumnName("winning_team_id")
                    .HasMaxLength(100);

                entity.Property(e => e.MvpParticipantId)
                    .HasColumnName("mvp_participant_id");

                entity.Property(e => e.AceParticipantId)
                    .HasColumnName("ace_participant_id");

                entity.Property(e => e.RiotMvpPuuid)
                    .HasColumnName("riot_mvp_puuid")
                    .HasMaxLength(100);

                entity.Property(e => e.PremierInfoJson)
                    .HasColumnName("premier_info_json");

                entity.HasIndex(e => e.GameStart);
                entity.HasIndex(e => e.QueueId);

                entity.HasMany(e => e.ValorantGameParticipants)
                    .WithOne(f => f.Game)
                    .HasForeignKey(f => f.MatchId)
                    .HasConstraintName("FK_Val_Games_Participants")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.ValorantGameTeams)
                    .WithOne(f => f.Game)
                    .HasForeignKey(f => f.MatchId)
                    .HasConstraintName("FK_Val_Games_Teams")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.ValorantGameRounds)
                    .WithOne(f => f.Game)
                    .HasForeignKey(f => f.MatchId)
                    .HasConstraintName("FK_Val_Games_Rounds")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.ValorantGameKills)
                    .WithOne(f => f.Game)
                    .HasForeignKey(f => f.MatchId)
                    .HasConstraintName("FK_Val_Games_Kills")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.ValorantGameRoundPlayerStats)
                    .WithOne(f => f.Game)
                    .HasForeignKey(f => f.MatchId)
                    .HasConstraintName("FK_Val_Games_Round_Player_Stats")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.ValorantGameEventPlayerLocations)
                    .WithOne(f => f.Game)
                    .HasForeignKey(f => f.MatchId)
                    .HasConstraintName("FK_Val_Games_Event_Player_Locations")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.ValorantGameRoundDamages)
                    .WithOne(f => f.Game)
                    .HasForeignKey(f => f.MatchId)
                    .HasConstraintName("FK_Val_Games_Round_Damages")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne<ValGameParticipant>()
                    .WithMany()
                    .HasForeignKey(e => e.MvpParticipantId)
                    .HasConstraintName("FK_ValGame_Mvp_Participant")
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ValGameParticipant>()
                    .WithMany()
                    .HasForeignKey(e => e.AceParticipantId)
                    .HasConstraintName("FK_ValGame_Ace_Participant")
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<ValGameTeam>(entity =>
            {
                entity.ToTable("ValorantGameTeam");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.TeamId)
                    .HasColumnName("team_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Won)
                    .HasColumnName("won");

                entity.Property(e => e.RoundsWon)
                    .HasColumnName("rounds_won");

                entity.Property(e => e.RoundsLost)
                    .HasColumnName("rounds_lost");

                entity.Property(e => e.Placement)
                    .HasColumnName("placement");

                entity.Property(e => e.RiotMvpPuuid)
                    .HasColumnName("riot_mvp_puuid")
                    .HasMaxLength(100);

                entity.Property(e => e.PremierRosterId)
                    .HasColumnName("premier_roster_id")
                    .HasMaxLength(100);

                entity.Property(e => e.PremierTeamName)
                    .HasColumnName("premier_team_name")
                    .HasMaxLength(100);

                entity.Property(e => e.PremierTeamTag)
                    .HasColumnName("premier_team_tag")
                    .HasMaxLength(100);
            });

            modelBuilder.Entity<ValGameParticipant>(entity =>
            {
                entity.ToTable("ValorantGameParticipant");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id");

                entity.Property(e => e.Puuid)
                    .HasColumnName("puuid")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.RiotIdGameName)
                    .HasColumnName("riot_id_game_name")
                    .HasMaxLength(150);

                entity.Property(e => e.RiotIdTagLine)
                    .HasColumnName("riot_id_tagline")
                    .HasMaxLength(50);

                entity.Property(e => e.TeamId)
                    .HasColumnName("team_id")
                    .HasMaxLength(100);

                entity.Property(e => e.PartyId)
                    .HasColumnName("party_id")
                    .HasMaxLength(100);

                entity.Property(e => e.Platform)
                    .HasColumnName("platform")
                    .HasMaxLength(20);

                entity.Property(e => e.AccountLevel)
                    .HasColumnName("account_level");

                entity.Property(e => e.PlayerCardId)
                    .HasColumnName("player_card_id")
                    .HasMaxLength(100);

                entity.Property(e => e.PlayerTitleId)
                    .HasColumnName("player_title_id")
                    .HasMaxLength(100);

                entity.Property(e => e.AgentId)
                    .HasColumnName("agent_id")
                    .HasMaxLength(100);

                entity.Property(e => e.AgentName)
                    .HasColumnName("agent_name")
                    .HasMaxLength(50);

                entity.Property(e => e.TierId)
                    .HasColumnName("tier_id");

                entity.Property(e => e.TierName)
                    .HasColumnName("tier_name")
                    .HasMaxLength(50);

                entity.Property(e => e.Score)
                    .HasColumnName("score");

                entity.Property(e => e.Kills)
                    .HasColumnName("kills");

                entity.Property(e => e.Deaths)
                    .HasColumnName("deaths");

                entity.Property(e => e.Assists)
                    .HasColumnName("assists");

                entity.Property(e => e.Headshots)
                    .HasColumnName("headshots");

                entity.Property(e => e.Bodyshots)
                    .HasColumnName("bodyshots");

                entity.Property(e => e.Legshots)
                    .HasColumnName("legshots");

                entity.Property(e => e.DamageDealt)
                    .HasColumnName("damage_dealt");

                entity.Property(e => e.DamageReceived)
                    .HasColumnName("damage_received");

                entity.Property(e => e.GrenadeCasts)
                    .HasColumnName("grenade_casts");

                entity.Property(e => e.Ability1Casts)
                    .HasColumnName("ability1_casts");

                entity.Property(e => e.Ability2Casts)
                    .HasColumnName("ability2_casts");

                entity.Property(e => e.UltimateCasts)
                    .HasColumnName("ultimate_casts");

                entity.Property(e => e.SpentOverall)
                    .HasColumnName("spent_overall");

                entity.Property(e => e.SpentAverage)
                    .HasColumnName("spent_average");

                entity.Property(e => e.LoadoutValueOverall)
                    .HasColumnName("loadout_value_overall");

                entity.Property(e => e.LoadoutValueAverage)
                    .HasColumnName("loadout_value_average");

                entity.Property(e => e.AfkRounds)
                    .HasColumnName("afk_rounds");

                entity.Property(e => e.RoundsInSpawn)
                    .HasColumnName("rounds_in_spawn");

                entity.Property(e => e.FriendlyFireIncoming)
                    .HasColumnName("friendly_fire_incoming");

                entity.Property(e => e.FriendlyFireOutgoing)
                    .HasColumnName("friendly_fire_outgoing");

                entity.Property(e => e.SessionPlaytimeMs)
                    .HasColumnName("session_playtime_ms");

                entity.Property(e => e.Win)
                    .HasColumnName("win");

                entity.Property(e => e.RrChange)
                    .HasColumnName("rr_change");

                entity.Property(e => e.PostGameTierId)
                    .HasColumnName("post_game_tier_id");

                entity.Property(e => e.PostGameTierName)
                    .HasColumnName("post_game_tier_name")
                    .HasMaxLength(50);

                entity.Property(e => e.PostGameRankedRating)
                    .HasColumnName("post_game_ranked_rating");

                entity.Property(e => e.TeamNumber)
                    .HasColumnName("team_number");

                entity.Property(e => e.PartyRrPenalty)
                    .HasColumnName("party_rr_penalty");

                entity.Property(e => e.IsRiotMatchMvp)
                    .HasColumnName("is_riot_match_mvp");

                entity.Property(e => e.IsRiotTeamMvp)
                    .HasColumnName("is_riot_team_mvp");

                entity.Property(e => e.BloomlineLevel)
                    .HasColumnName("bloomline_level");

                entity.Property(e => e.PreferredLevelBorderId)
                    .HasColumnName("preferred_level_border_id")
                    .HasMaxLength(100);

                entity.HasAlternateKey(e => new { e.MatchId, e.Puuid })
                    .HasName("AK_ValGameParticipant_MatchId_Puuid");

                entity.HasIndex(e => e.PlayerId);
                entity.HasIndex(e => e.Puuid);

                entity.HasOne(e => e.Player)
                    .WithMany(f => f.ValorantGameParticipants)
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_Player_Val_Game_Participant")
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<ValGameParticipantStat>(entity =>
            {
                entity.ToTable("ValorantGameParticipantStat");

                entity.Property(e => e.ValGameParticipantId)
                    .ValueGeneratedNever()
                    .HasColumnName("val_game_participant_id")
                    .IsRequired();

                entity.HasKey(e => e.ValGameParticipantId);

                entity.Property(e => e.RoundsPlayed)
                    .HasColumnName("rounds_played");

                entity.Property(e => e.Acs)
                    .HasColumnName("acs");

                entity.Property(e => e.Kda)
                    .HasColumnName("kda");

                entity.Property(e => e.KdRatio)
                    .HasColumnName("kd_ratio");

                entity.Property(e => e.KillParticipationPercent)
                    .HasColumnName("kill_participation_percent");

                entity.Property(e => e.Adr)
                    .HasColumnName("adr");

                entity.Property(e => e.DamageDeltaPerRound)
                    .HasColumnName("damage_delta_per_round");

                entity.Property(e => e.HeadshotPercent)
                    .HasColumnName("headshot_percent");

                entity.Property(e => e.FirstKills)
                    .HasColumnName("first_kills");

                entity.Property(e => e.FirstDeaths)
                    .HasColumnName("first_deaths");

                entity.Property(e => e.KastPercent)
                    .HasColumnName("kast_percent");

                entity.Property(e => e.DoubleKills)
                    .HasColumnName("double_kills");

                entity.Property(e => e.TripleKills)
                    .HasColumnName("triple_kills");

                entity.Property(e => e.QuadraKills)
                    .HasColumnName("quadra_kills");

                entity.Property(e => e.Aces)
                    .HasColumnName("aces");

                entity.Property(e => e.ClutchesWon)
                    .HasColumnName("clutches_won");

                entity.Property(e => e.SpikePlants)
                    .HasColumnName("spike_plants");

                entity.Property(e => e.SpikeDefuses)
                    .HasColumnName("spike_defuses");

                entity.Property(e => e.KnifeKills)
                    .HasColumnName("knife_kills");

                entity.Property(e => e.EconRating)
                    .HasColumnName("econ_rating");

                entity.Property(e => e.Rating)
                    .HasColumnName("rating");

                entity.Property(e => e.AttackRounds)
                    .HasColumnName("attack_rounds");

                entity.Property(e => e.AttackRoundsWon)
                    .HasColumnName("attack_rounds_won");

                entity.Property(e => e.AttackKills)
                    .HasColumnName("attack_kills");

                entity.Property(e => e.AttackDeaths)
                    .HasColumnName("attack_deaths");

                entity.Property(e => e.AttackScore)
                    .HasColumnName("attack_score");

                entity.Property(e => e.DefenseRounds)
                    .HasColumnName("defense_rounds");

                entity.Property(e => e.DefenseRoundsWon)
                    .HasColumnName("defense_rounds_won");

                entity.Property(e => e.DefenseKills)
                    .HasColumnName("defense_kills");

                entity.Property(e => e.DefenseDeaths)
                    .HasColumnName("defense_deaths");

                entity.Property(e => e.DefenseScore)
                    .HasColumnName("defense_score");

                entity.Property(e => e.PistolRounds)
                    .HasColumnName("pistol_rounds");

                entity.Property(e => e.PistolRoundsWon)
                    .HasColumnName("pistol_rounds_won");

                entity.Property(e => e.EcoRounds)
                    .HasColumnName("eco_rounds");

                entity.Property(e => e.EcoRoundsWon)
                    .HasColumnName("eco_rounds_won");

                entity.Property(e => e.ForceBuyRounds)
                    .HasColumnName("force_buy_rounds");

                entity.Property(e => e.ForceBuyRoundsWon)
                    .HasColumnName("force_buy_rounds_won");

                entity.Property(e => e.FullBuyRounds)
                    .HasColumnName("full_buy_rounds");

                entity.Property(e => e.FullBuyRoundsWon)
                    .HasColumnName("full_buy_rounds_won");

                entity.Property(e => e.TradeKills)
                    .HasColumnName("trade_kills");

                entity.Property(e => e.TradedDeaths)
                    .HasColumnName("traded_deaths");

                entity.Property(e => e.ClutchAttempts)
                    .HasColumnName("clutch_attempts");

                entity.Property(e => e.Clutch1v1Won)
                    .HasColumnName("clutch1v1_won");

                entity.Property(e => e.Clutch1v2Won)
                    .HasColumnName("clutch1v2_won");

                entity.Property(e => e.Clutch1v3Won)
                    .HasColumnName("clutch1v3_won");

                entity.Property(e => e.Clutch1v4Won)
                    .HasColumnName("clutch1v4_won");

                entity.Property(e => e.Clutch1v5Won)
                    .HasColumnName("clutch1v5_won");

                entity.Property(e => e.AverageKillDistanceMeters)
                    .HasColumnName("average_kill_distance_meters");

                entity.Property(e => e.LongestKillDistanceMeters)
                    .HasColumnName("longest_kill_distance_meters");

                entity.Property(e => e.ComputedOn)
                    .HasColumnName("computed_on");

                entity.HasOne(e => e.Participant)
                    .WithOne(p => p.Stats)
                    .HasForeignKey<ValGameParticipantStat>(e => e.ValGameParticipantId)
                    .HasConstraintName("FK_Val_Game_Participant_Stat")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ValGameRound>(entity =>
            {
                entity.ToTable("ValorantGameRound");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.RoundNumber)
                    .HasColumnName("round_number");

                entity.Property(e => e.Result)
                    .HasColumnName("result")
                    .HasMaxLength(100);

                entity.Property(e => e.Ceremony)
                    .HasColumnName("ceremony")
                    .HasMaxLength(100);

                entity.Property(e => e.WinningTeam)
                    .HasColumnName("winning_team")
                    .HasMaxLength(100);

                entity.Property(e => e.WinningTeamRole)
                    .HasColumnName("winning_team_role")
                    .HasMaxLength(50);

                entity.Property(e => e.FirstBloodPuuid)
                    .HasColumnName("first_blood_puuid")
                    .HasMaxLength(100);

                entity.Property(e => e.FirstBloodTeam)
                    .HasColumnName("first_blood_team")
                    .HasMaxLength(100);

                entity.Property(e => e.CeremonyPlayerPuuid)
                    .HasColumnName("ceremony_player_puuid")
                    .HasMaxLength(100);

                entity.Property(e => e.CeremonyTeam)
                    .HasColumnName("ceremony_team")
                    .HasMaxLength(100);

                entity.Property(e => e.PlantTimeMs)
                    .HasColumnName("plant_time_ms");

                entity.Property(e => e.PlantSite)
                    .HasColumnName("plant_site")
                    .HasMaxLength(10);

                entity.Property(e => e.PlantPlayerPuuid)
                    .HasColumnName("plant_player_puuid")
                    .HasMaxLength(100);

                entity.Property(e => e.DefuseTimeMs)
                    .HasColumnName("defuse_time_ms");

                entity.Property(e => e.DefusePlayerPuuid)
                    .HasColumnName("defuse_player_puuid")
                    .HasMaxLength(100);

                entity.Property(e => e.AttackingTeam)
                    .HasColumnName("attacking_team")
                    .HasMaxLength(100);

                entity.Property(e => e.PlantX)
                    .HasColumnName("plant_x");

                entity.Property(e => e.PlantY)
                    .HasColumnName("plant_y");

                entity.Property(e => e.PlantZone)
                    .HasColumnName("plant_zone")
                    .HasMaxLength(100);

                entity.Property(e => e.DefuseX)
                    .HasColumnName("defuse_x");

                entity.Property(e => e.DefuseY)
                    .HasColumnName("defuse_y");

                entity.HasIndex(e => new { e.MatchId, e.RoundNumber });
            });

            modelBuilder.Entity<ValGameKill>(entity =>
            {
                entity.ToTable("ValorantGameKill");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.RoundNumber)
                    .HasColumnName("round_number");

                entity.Property(e => e.TimeInRoundMs)
                    .HasColumnName("time_in_round_ms");

                entity.Property(e => e.TimeInMatchMs)
                    .HasColumnName("time_in_match_ms");

                entity.Property(e => e.KillerPuuid)
                    .HasColumnName("killer_puuid")
                    .HasMaxLength(100);

                entity.Property(e => e.KillerTeam)
                    .HasColumnName("killer_team")
                    .HasMaxLength(100);

                entity.Property(e => e.VictimPuuid)
                    .HasColumnName("victim_puuid")
                    .HasMaxLength(100);

                entity.Property(e => e.VictimTeam)
                    .HasColumnName("victim_team")
                    .HasMaxLength(100);

                entity.Property(e => e.AssistantsCount)
                    .HasColumnName("assistants_count");

                entity.Property(e => e.AssistantPuuids)
                    .HasColumnName("assistant_puuids")
                    .HasMaxLength(500);

                entity.Property(e => e.WeaponId)
                    .HasColumnName("weapon_id")
                    .HasMaxLength(100);

                entity.Property(e => e.WeaponName)
                    .HasColumnName("weapon_name")
                    .HasMaxLength(100);

                entity.Property(e => e.WeaponType)
                    .HasColumnName("weapon_type")
                    .HasMaxLength(50);

                entity.Property(e => e.SecondaryFireMode)
                    .HasColumnName("secondary_fire_mode");

                entity.Property(e => e.VictimX)
                    .HasColumnName("victim_x");

                entity.Property(e => e.VictimY)
                    .HasColumnName("victim_y");

                entity.Property(e => e.KillerX)
                    .HasColumnName("killer_x");

                entity.Property(e => e.KillerY)
                    .HasColumnName("killer_y");

                entity.Property(e => e.KillerViewRadians)
                    .HasColumnName("killer_view_radians");

                entity.Property(e => e.DistanceMeters)
                    .HasColumnName("distance_meters");

                entity.Property(e => e.VictimZone)
                    .HasColumnName("victim_zone")
                    .HasMaxLength(100);

                entity.Property(e => e.KillerZone)
                    .HasColumnName("killer_zone")
                    .HasMaxLength(100);

                entity.HasIndex(e => new { e.MatchId, e.RoundNumber });
            });

            modelBuilder.Entity<ValGameRoundPlayerStat>(entity =>
            {
                entity.ToTable("ValorantGameRoundPlayerStat");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.RoundNumber)
                    .HasColumnName("round_number");

                entity.Property(e => e.Puuid)
                    .HasColumnName("puuid")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Team)
                    .HasColumnName("team")
                    .HasMaxLength(100);

                entity.Property(e => e.LoadoutValue)
                    .HasColumnName("loadout_value");

                entity.Property(e => e.Remaining)
                    .HasColumnName("remaining");

                entity.Property(e => e.WeaponId)
                    .HasColumnName("weapon_id")
                    .HasMaxLength(100);

                entity.Property(e => e.WeaponName)
                    .HasColumnName("weapon_name")
                    .HasMaxLength(100);

                entity.Property(e => e.ArmorId)
                    .HasColumnName("armor_id")
                    .HasMaxLength(100);

                entity.Property(e => e.ArmorName)
                    .HasColumnName("armor_name")
                    .HasMaxLength(100);

                entity.Property(e => e.Score)
                    .HasColumnName("score");

                entity.Property(e => e.Kills)
                    .HasColumnName("kills");

                entity.Property(e => e.Headshots)
                    .HasColumnName("headshots");

                entity.Property(e => e.Bodyshots)
                    .HasColumnName("bodyshots");

                entity.Property(e => e.Legshots)
                    .HasColumnName("legshots");

                entity.Property(e => e.Damage)
                    .HasColumnName("damage");

                entity.Property(e => e.WasAfk)
                    .HasColumnName("was_afk");

                entity.HasIndex(e => new { e.MatchId, e.RoundNumber });

                entity.Property(e => e.ReceivedPenalty)
                    .HasColumnName("received_penalty");

                entity.Property(e => e.StayedInSpawn)
                    .HasColumnName("stayed_in_spawn");
            });

            modelBuilder.Entity<ValGameParticipantPerformance>(entity =>
            {
                entity.ToTable("ValorantGameParticipantPerformance");

                entity.Property(e => e.ValGameParticipantId)
                    .ValueGeneratedNever()
                    .HasColumnName("val_game_participant_id")
                    .IsRequired();

                entity.HasKey(e => e.ValGameParticipantId);

                entity.Property(e => e.Score)
                    .HasColumnName("score");

                entity.Property(e => e.Grade)
                    .HasColumnName("grade")
                    .HasMaxLength(100);

                entity.Property(e => e.CombatKillImpact)
                    .HasColumnName("combat_kill_impact")
                    .HasMaxLength(100);

                entity.Property(e => e.CombatDeathImpact)
                    .HasColumnName("combat_death_impact")
                    .HasMaxLength(100);

                entity.Property(e => e.CombatDamage)
                    .HasColumnName("combat_damage")
                    .HasMaxLength(100);

                entity.Property(e => e.CombatTrades)
                    .HasColumnName("combat_trades")
                    .HasMaxLength(100);

                entity.Property(e => e.UtilityAssists)
                    .HasColumnName("utility_assists")
                    .HasMaxLength(100);

                entity.Property(e => e.UtilityPlants)
                    .HasColumnName("utility_plants")
                    .HasMaxLength(100);

                entity.Property(e => e.UtilityDefuses)
                    .HasColumnName("utility_defuses")
                    .HasMaxLength(100);

                entity.Property(e => e.UtilityUsage)
                    .HasColumnName("utility_usage")
                    .HasMaxLength(100);

                entity.Property(e => e.AdjustedKills)
                    .HasColumnName("adjusted_kills");

                entity.Property(e => e.AdjustedDeaths)
                    .HasColumnName("adjusted_deaths");

                entity.Property(e => e.Assists)
                    .HasColumnName("assists");

                entity.Property(e => e.Damage)
                    .HasColumnName("damage");

                entity.Property(e => e.Trades)
                    .HasColumnName("trades");

                entity.Property(e => e.UtilityUsagePerRound)
                    .HasColumnName("utility_usage_per_round");

                entity.Property(e => e.Plants)
                    .HasColumnName("plants");

                entity.Property(e => e.Defuses)
                    .HasColumnName("defuses");

                entity.HasOne(e => e.Participant)
                    .WithOne(p => p.Performance)
                    .HasForeignKey<ValGameParticipantPerformance>(e => e.ValGameParticipantId)
                    .HasConstraintName("FK_Val_Game_Participant_Performance")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ValGameEventPlayerLocation>(entity =>
            {
                entity.ToTable("ValorantGameEventPlayerLocation");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.RoundNumber)
                    .HasColumnName("round_number");

                entity.Property(e => e.EventType)
                    .HasColumnName("event_type")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.ValGameKillId)
                    .HasColumnName("val_game_kill_id");

                entity.Property(e => e.Puuid)
                    .HasColumnName("puuid")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Team)
                    .HasColumnName("team")
                    .HasMaxLength(100);

                entity.Property(e => e.X)
                    .HasColumnName("x");

                entity.Property(e => e.Y)
                    .HasColumnName("y");

                entity.Property(e => e.ViewRadians)
                    .HasColumnName("view_radians");

                entity.HasIndex(e => new { e.MatchId, e.RoundNumber });

                // NoAction: the kill and its snapshot both hang off the match, whose cascade already removes
                // them; a second cascade path from the kill would be refused by SQL Server.
                entity.HasOne(e => e.Kill)
                    .WithMany(k => k.PlayerLocations)
                    .HasForeignKey(e => e.ValGameKillId)
                    .HasConstraintName("FK_Val_Game_Kill_Player_Locations")
                    .OnDelete(DeleteBehavior.NoAction);
            });

            modelBuilder.Entity<ValGameRoundDamage>(entity =>
            {
                entity.ToTable("ValorantGameRoundDamage");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.MatchId)
                    .HasColumnName("match_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.RoundNumber)
                    .HasColumnName("round_number");

                entity.Property(e => e.AttackerPuuid)
                    .HasColumnName("attacker_puuid")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.ReceiverPuuid)
                    .HasColumnName("receiver_puuid")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Damage)
                    .HasColumnName("damage");

                entity.Property(e => e.Headshots)
                    .HasColumnName("headshots");

                entity.Property(e => e.Bodyshots)
                    .HasColumnName("bodyshots");

                entity.Property(e => e.Legshots)
                    .HasColumnName("legshots");

                entity.HasIndex(e => new { e.MatchId, e.RoundNumber });
            });

            modelBuilder.Entity<ValGameParticipantAccolade>(entity =>
            {
                entity.ToTable("ValorantGameParticipantAccolade");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.ValGameParticipantId)
                    .HasColumnName("val_game_participant_id");

                entity.Property(e => e.AccoladeId)
                    .HasColumnName("accolade_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Type)
                    .HasColumnName("type")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Value)
                    .HasColumnName("value");

                entity.Property(e => e.IsActRecord)
                    .HasColumnName("is_act_record");

                entity.HasIndex(e => new { e.ValGameParticipantId, e.AccoladeId }).IsUnique();

                entity.HasOne(e => e.Participant)
                    .WithMany(p => p.Accolades)
                    .HasForeignKey(e => e.ValGameParticipantId)
                    .HasConstraintName("FK_Val_Game_Participant_Accolades")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ValorantSeasonResult>(entity =>
            {
                entity.ToTable("ValorantSeasonResult");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id");

                entity.Property(e => e.SeasonId)
                    .HasColumnName("season_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.SeasonShort)
                    .HasColumnName("season_short")
                    .HasMaxLength(100);

                entity.Property(e => e.ActRankTierId)
                    .HasColumnName("act_rank_tier_id");

                entity.Property(e => e.ActRankTierName)
                    .HasColumnName("act_rank_tier_name")
                    .HasMaxLength(100);

                entity.Property(e => e.EndTierId)
                    .HasColumnName("end_tier_id");

                entity.Property(e => e.EndTierName)
                    .HasColumnName("end_tier_name")
                    .HasMaxLength(100);

                entity.Property(e => e.EndRr)
                    .HasColumnName("end_rr");

                entity.Property(e => e.Games)
                    .HasColumnName("games");

                entity.Property(e => e.Wins)
                    .HasColumnName("wins");

                entity.Property(e => e.WinsWithPlacements)
                    .HasColumnName("wins_with_placements");

                entity.Property(e => e.GamesNeededForRating)
                    .HasColumnName("games_needed_for_rating");

                entity.Property(e => e.LeaderboardRank)
                    .HasColumnName("leaderboard_rank");

                entity.Property(e => e.RankingSchema)
                    .HasColumnName("ranking_schema")
                    .HasMaxLength(100);

                entity.Property(e => e.ActWinsJson)
                    .HasColumnName("act_wins_json");

                entity.Property(e => e.PrestigeJson)
                    .HasColumnName("prestige_json");

                entity.Property(e => e.RefreshedOn)
                    .HasColumnName("refreshed_on");

                entity.HasIndex(e => new { e.PlayerId, e.SeasonId }).IsUnique();

                entity.HasOne(e => e.Player)
                    .WithMany(f => f.ValorantSeasonResults)
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_Player_ValorantSeasonResult")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ValorantAgentMastery>(entity =>
            {
                entity.ToTable("ValorantAgentMastery");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id");

                entity.Property(e => e.AgentId)
                    .HasColumnName("agent_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.AgentName)
                    .HasColumnName("agent_name")
                    .HasMaxLength(100);

                entity.Property(e => e.Level)
                    .HasColumnName("level");

                entity.Property(e => e.TracksJson)
                    .HasColumnName("tracks_json");

                entity.Property(e => e.FlourishShortLevel)
                    .HasColumnName("flourish_short_level");

                entity.Property(e => e.FlourishLongLevel)
                    .HasColumnName("flourish_long_level");

                entity.Property(e => e.HypeId)
                    .HasColumnName("hype_id")
                    .HasMaxLength(100);

                entity.Property(e => e.BackgroundId)
                    .HasColumnName("background_id")
                    .HasMaxLength(100);

                entity.Property(e => e.ClipId)
                    .HasColumnName("clip_id")
                    .HasMaxLength(100);

                entity.Property(e => e.BorderId)
                    .HasColumnName("border_id")
                    .HasMaxLength(100);

                entity.Property(e => e.RefreshedOn)
                    .HasColumnName("refreshed_on");

                entity.HasIndex(e => new { e.PlayerId, e.AgentId }).IsUnique();

                entity.HasOne(e => e.Player)
                    .WithMany(f => f.ValorantAgentMasteries)
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_Player_ValorantAgentMastery")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LoLChampionMastery>(entity =>
            {
                entity.ToTable("LoLChampionMastery");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id");

                entity.Property(e => e.ChampionId)
                    .HasColumnName("champion_id");

                entity.Property(e => e.Level)
                    .HasColumnName("level");

                entity.Property(e => e.Points)
                    .HasColumnName("points");

                entity.Property(e => e.LastPlayedOn)
                    .HasColumnName("last_played_on");

                entity.Property(e => e.SeasonMilestone)
                    .HasColumnName("season_milestone");

                entity.Property(e => e.MarksRequired)
                    .HasColumnName("marks_required");

                entity.Property(e => e.MarksEarned)
                    .HasColumnName("marks_earned");

                entity.Property(e => e.ReadOn)
                    .HasColumnName("read_on");

                entity.HasIndex(e => new { e.PlayerId, e.ChampionId }).IsUnique();

                entity.HasOne(e => e.Player)
                    .WithMany(f => f.LolChampionMasteries)
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_Player_LoLChampionMastery")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LoLSeason>(entity =>
            {
                entity.ToTable("LoLSeason");

                entity.Property(e => e.Id)
                    .ValueGeneratedNever()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.StartsOn)
                    .HasColumnName("starts_on");

                entity.Property(e => e.EndsOn)
                    .HasColumnName("ends_on");

                entity.Property(e => e.Year)
                    .HasColumnName("year");

                entity.Property(e => e.Split)
                    .HasColumnName("split");

                entity.Property(e => e.RankedSeason)
                    .HasColumnName("ranked_season")
                    .HasMaxLength(LoLSeason.RankedSeasonMaxLength)
                    .IsRequired();

                // Riot's season IDs as the League client lists them (lol-challenges/v1/seasons, read on 2026-12-13).
                // The ranked seasons are written by hand: 2023 and 2024 reset the ranks at every split, 2025 and 2026
                // once a year. A season the client announces later is added by the client profile report.
                entity.HasData(
                    new LoLSeason { Id = 1, StartsOn = new DateTime(2011, 1, 1, 6, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2011, 12, 31, 6, 0, 0, DateTimeKind.Utc), Year = 2011, Split = null, RankedSeason = "S1" },
                    new LoLSeason { Id = 2, StartsOn = new DateTime(2012, 1, 1, 6, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2012, 12, 31, 6, 0, 0, DateTimeKind.Utc), Year = 2012, Split = null, RankedSeason = "S2" },
                    new LoLSeason { Id = 3, StartsOn = new DateTime(2013, 1, 21, 6, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2013, 11, 11, 6, 0, 0, DateTimeKind.Utc), Year = 2013, Split = null, RankedSeason = "S3" },
                    new LoLSeason { Id = 4, StartsOn = new DateTime(2014, 1, 21, 6, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2014, 11, 11, 6, 0, 0, DateTimeKind.Utc), Year = 2014, Split = null, RankedSeason = "S4" },
                    new LoLSeason { Id = 5, StartsOn = new DateTime(2015, 1, 21, 6, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2015, 11, 10, 16, 1, 0, DateTimeKind.Utc), Year = 2015, Split = null, RankedSeason = "S5" },
                    new LoLSeason { Id = 6, StartsOn = new DateTime(2016, 1, 20, 2, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2016, 11, 8, 0, 5, 0, DateTimeKind.Utc), Year = 2016, Split = null, RankedSeason = "S6" },
                    new LoLSeason { Id = 7, StartsOn = new DateTime(2016, 12, 7, 5, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2017, 11, 8, 0, 5, 0, DateTimeKind.Utc), Year = 2017, Split = null, RankedSeason = "S7" },
                    new LoLSeason { Id = 8, StartsOn = new DateTime(2018, 1, 16, 0, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2018, 11, 13, 0, 5, 0, DateTimeKind.Utc), Year = 2018, Split = null, RankedSeason = "S8" },
                    new LoLSeason { Id = 9, StartsOn = new DateTime(2019, 1, 24, 5, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2019, 11, 19, 0, 1, 0, DateTimeKind.Utc), Year = 2019, Split = null, RankedSeason = "S9" },
                    new LoLSeason { Id = 10, StartsOn = new DateTime(2020, 1, 10, 4, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2020, 11, 10, 0, 0, 1, DateTimeKind.Utc), Year = 2020, Split = null, RankedSeason = "S2020" },
                    new LoLSeason { Id = 11, StartsOn = new DateTime(2021, 1, 8, 4, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2021, 11, 15, 23, 59, 59, DateTimeKind.Utc), Year = 2021, Split = null, RankedSeason = "S2021" },
                    new LoLSeason { Id = 12, StartsOn = new DateTime(2022, 1, 7, 4, 0, 1, DateTimeKind.Utc), EndsOn = new DateTime(2022, 11, 14, 23, 59, 59, DateTimeKind.Utc), Year = 2022, Split = null, RankedSeason = "S2022" },
                    new LoLSeason { Id = 13, StartsOn = new DateTime(2023, 1, 11, 5, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2023, 7, 17, 22, 59, 59, DateTimeKind.Utc), Year = 2023, Split = 1, RankedSeason = "S2023 S1" },
                    new LoLSeason { Id = 14, StartsOn = new DateTime(2023, 7, 19, 11, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2024, 1, 9, 23, 59, 59, DateTimeKind.Utc), Year = 2023, Split = 2, RankedSeason = "S2023 S2" },
                    new LoLSeason { Id = 15, StartsOn = new DateTime(2024, 1, 10, 12, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2024, 5, 14, 22, 59, 59, DateTimeKind.Utc), Year = 2024, Split = 1, RankedSeason = "S2024 S1" },
                    new LoLSeason { Id = 16, StartsOn = new DateTime(2024, 5, 15, 11, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2024, 9, 24, 22, 59, 59, DateTimeKind.Utc), Year = 2024, Split = 2, RankedSeason = "S2024 S2" },
                    new LoLSeason { Id = 17, StartsOn = new DateTime(2024, 9, 25, 11, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2025, 1, 8, 23, 59, 59, DateTimeKind.Utc), Year = 2024, Split = 3, RankedSeason = "S2024 S3" },
                    new LoLSeason { Id = 18, StartsOn = new DateTime(2025, 1, 9, 12, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2025, 4, 29, 22, 59, 59, DateTimeKind.Utc), Year = 2025, Split = 1, RankedSeason = "S2025" },
                    new LoLSeason { Id = 19, StartsOn = new DateTime(2025, 4, 30, 11, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2025, 8, 26, 22, 59, 59, DateTimeKind.Utc), Year = 2025, Split = 2, RankedSeason = "S2025" },
                    new LoLSeason { Id = 20, StartsOn = new DateTime(2025, 8, 27, 11, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2026, 1, 7, 23, 59, 59, DateTimeKind.Utc), Year = 2025, Split = 3, RankedSeason = "S2025" },
                    new LoLSeason { Id = 21, StartsOn = new DateTime(2026, 1, 8, 12, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2026, 4, 28, 22, 59, 59, DateTimeKind.Utc), Year = 2026, Split = 1, RankedSeason = "S2026" },
                    new LoLSeason { Id = 22, StartsOn = new DateTime(2026, 4, 29, 11, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2026, 7, 28, 22, 59, 59, DateTimeKind.Utc), Year = 2026, Split = 2, RankedSeason = "S2026" },
                    new LoLSeason { Id = 23, StartsOn = new DateTime(2026, 7, 29, 11, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2027, 1, 6, 23, 59, 0, DateTimeKind.Utc), Year = 2026, Split = 3, RankedSeason = "S2026" },
                    new LoLSeason { Id = 24, StartsOn = new DateTime(2027, 1, 7, 12, 0, 0, DateTimeKind.Utc), EndsOn = new DateTime(2027, 4, 6, 22, 59, 0, DateTimeKind.Utc), Year = 2027, Split = 1, RankedSeason = "S2027" });
            });

            modelBuilder.Entity<LoLRankedSeason>(entity =>
            {
                entity.ToTable("LoLRankedSeason");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id");

                entity.Property(e => e.QueueType)
                    .HasColumnName("queue_type")
                    .HasMaxLength(LoLRankedSeason.QueueTypeMaxLength)
                    .IsRequired();

                entity.Property(e => e.SeasonId)
                    .HasColumnName("season_id");

                entity.Property(e => e.EndTier)
                    .HasColumnName("end_tier")
                    .HasMaxLength(LoLRankedSeason.TierMaxLength);

                entity.Property(e => e.EndDivision)
                    .HasColumnName("end_division")
                    .HasMaxLength(LoLRankedSeason.DivisionMaxLength);

                entity.Property(e => e.EndLp)
                    .HasColumnName("end_lp");

                entity.Property(e => e.HighestTier)
                    .HasColumnName("highest_tier")
                    .HasMaxLength(LoLRankedSeason.TierMaxLength);

                entity.Property(e => e.HighestDivision)
                    .HasColumnName("highest_division")
                    .HasMaxLength(LoLRankedSeason.DivisionMaxLength);

                entity.Property(e => e.HighestLp)
                    .HasColumnName("highest_lp");

                entity.Property(e => e.Wins)
                    .HasColumnName("wins");

                entity.Property(e => e.Losses)
                    .HasColumnName("losses");

                entity.Property(e => e.MainChampionId)
                    .HasColumnName("main_champion_id");

                entity.Property(e => e.MainChampionName)
                    .HasColumnName("main_champion_name")
                    .HasMaxLength(LoLRankedSeason.MainChampionNameMaxLength);

                entity.Property(e => e.MainChampionGames)
                    .HasColumnName("main_champion_games");

                entity.Property(e => e.MainChampionWins)
                    .HasColumnName("main_champion_wins");

                entity.Property(e => e.Source)
                    .HasColumnName("source")
                    .HasMaxLength(LoLRankedSeason.SourceMaxLength)
                    .IsRequired();

                entity.Property(e => e.ReadOn)
                    .HasColumnName("read_on");

                entity.HasIndex(e => new { e.PlayerId, e.QueueType, e.SeasonId }).IsUnique();

                entity.HasOne(e => e.Player)
                    .WithMany(f => f.LolRankedSeasons)
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_Player_LoLRankedSeason")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Season)
                    .WithMany(f => f.Ranks)
                    .HasForeignKey(e => e.SeasonId)
                    .HasConstraintName("FK_LoLSeason_LoLRankedSeason")
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<LoLApexCutoff>(entity =>
            {
                entity.ToTable("LoLApexCutoff");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Day)
                    .HasColumnName("day");

                entity.Property(e => e.QueueType)
                    .HasColumnName("queue_type")
                    .HasMaxLength(LoLRankedSeason.QueueTypeMaxLength)
                    .IsRequired();

                entity.Property(e => e.Tier)
                    .HasColumnName("tier")
                    .HasMaxLength(LoLRankedSeason.TierMaxLength)
                    .IsRequired();

                entity.Property(e => e.Places)
                    .HasColumnName("places");

                entity.Property(e => e.MinLp)
                    .HasColumnName("min_lp");

                entity.Property(e => e.ReadOn)
                    .HasColumnName("read_on");

                entity.HasIndex(e => new { e.Day, e.QueueType, e.Tier }).IsUnique();
            });

            modelBuilder.Entity<ValorantAccoladeSummary>(entity =>
            {
                entity.ToTable("ValorantAccoladeSummary");

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd()
                    .HasColumnName("id")
                    .IsRequired();

                entity.HasKey(e => e.Id);

                entity.Property(e => e.PlayerId)
                    .HasColumnName("player_id");

                entity.Property(e => e.SeasonId)
                    .HasColumnName("season_id")
                    .HasMaxLength(100);

                entity.Property(e => e.SeasonShort)
                    .HasColumnName("season_short")
                    .HasMaxLength(100);

                entity.Property(e => e.AccoladeId)
                    .HasColumnName("accolade_id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Type)
                    .HasColumnName("type")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Count)
                    .HasColumnName("count");

                entity.Property(e => e.BestValue)
                    .HasColumnName("best_value");

                entity.Property(e => e.RefreshedOn)
                    .HasColumnName("refreshed_on");

                entity.HasIndex(e => new { e.PlayerId, e.SeasonId, e.AccoladeId });

                entity.HasOne(e => e.Player)
                    .WithMany(f => f.ValorantAccoladeSummaries)
                    .HasForeignKey(e => e.PlayerId)
                    .HasConstraintName("FK_Player_ValorantAccoladeSummary")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ValorantPremierTeam>(entity =>
            {
                entity.ToTable("ValorantPremierTeam");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .IsRequired()
                    .HasMaxLength(100);

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Name)
                    .HasColumnName("name")
                    .HasMaxLength(100);

                entity.Property(e => e.Tag)
                    .HasColumnName("tag")
                    .HasMaxLength(100);

                entity.Property(e => e.IconId)
                    .HasColumnName("icon_id")
                    .HasMaxLength(100);

                entity.Property(e => e.ImageUrl)
                    .HasColumnName("image_url")
                    .HasMaxLength(500);

                entity.Property(e => e.PrimaryColor)
                    .HasColumnName("primary_color")
                    .HasMaxLength(100);

                entity.Property(e => e.SecondaryColor)
                    .HasColumnName("secondary_color")
                    .HasMaxLength(100);

                entity.Property(e => e.TertiaryColor)
                    .HasColumnName("tertiary_color")
                    .HasMaxLength(100);

                entity.Property(e => e.CreatedOn)
                    .HasColumnName("created_on");

                entity.Property(e => e.CurrentSeasonId)
                    .HasColumnName("current_season_id")
                    .HasMaxLength(100);

                entity.Property(e => e.CurrentSeasonName)
                    .HasColumnName("current_season_name")
                    .HasMaxLength(100);

                entity.Property(e => e.Enrolled)
                    .HasColumnName("enrolled");

                entity.Property(e => e.Conference)
                    .HasColumnName("conference")
                    .HasMaxLength(100);

                entity.Property(e => e.Division)
                    .HasColumnName("division");

                entity.Property(e => e.Points)
                    .HasColumnName("points");

                entity.Property(e => e.Wins)
                    .HasColumnName("wins");

                entity.Property(e => e.Losses)
                    .HasColumnName("losses");

                entity.Property(e => e.RoundsWon)
                    .HasColumnName("rounds_won");

                entity.Property(e => e.RoundsLost)
                    .HasColumnName("rounds_lost");

                entity.Property(e => e.MembersJson)
                    .HasColumnName("members_json");

                entity.Property(e => e.SeasonsJson)
                    .HasColumnName("seasons_json");

                entity.Property(e => e.RefreshedOn)
                    .HasColumnName("refreshed_on");
            });

            ConfigureUtcDates(modelBuilder);
        }

        /// <summary>
        /// Forces every date of the model through a UTC round-trip.
        /// <para>
        /// SQL Server datetime2 columns carry no offset, so EF materializes every date with an
        /// <see cref="DateTimeKind.Unspecified"/> kind, and System.Text.Json then serializes it without the
        /// trailing "Z" — leaving clients to guess the zone, and getting it wrong by their own UTC offset.
        /// Everything is written in UTC, so the kind is restored on read and enforced on write.
        /// </para>
        /// </summary>
        /// <param name="modelBuilder">Model builder.</param>
        private static void ConfigureUtcDates(ModelBuilder modelBuilder)
        {
            var toUtc = new ValueConverter<DateTime, DateTime>(
                v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : DateTime.SpecifyKind(v, DateTimeKind.Utc),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

            var nullableToUtc = new ValueConverter<DateTime?, DateTime?>(
                v => v.HasValue
                    ? (v.Value.Kind == DateTimeKind.Local ? v.Value.ToUniversalTime() : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc))
                    : v,
                v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTime))
                    {
                        property.SetValueConverter(toUtc);
                    }
                    else if (property.ClrType == typeof(DateTime?))
                    {
                        property.SetValueConverter(nullableToUtc);
                    }
                }
            }
        }
    }
}