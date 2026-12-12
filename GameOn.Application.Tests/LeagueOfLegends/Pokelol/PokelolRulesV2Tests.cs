// <copyright file="PokelolRulesV2Tests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;
    using Xunit;

    /// <summary>
    /// The rules of version 2: rests instead of whims, sadness counted to a certain leave, the whole rune page and
    /// the summoner spells imposed, items checked during the game, the defeat when the team falls, the end at
    /// Challenger, runs set aside. An older run keeps going without the stricter ones.
    /// </summary>
    public class PokelolRulesV2Tests
    {
        private const string Garen = "86";

        private static readonly List<int> AnnieItems = new List<int> { 3118, 4646, 4645, 3020, 3116, 3152 };

        private static readonly PokelolRunePage AnniePage = new PokelolRunePage
        {
            Keystone = 8112,
            Primary = 8100,
            Sub = 8200,
            Perks = new List<int> { 8112, 8126, 8140, 8105, 8224, 8233 },
            Shards = new List<int> { 5008, 5008, 5001 },
        };

        /// <summary>
        /// At the affinity limit a champion rests: a game with it does not count, and after two games without it,
        /// it is back one point under the limit.
        /// </summary>
        [Fact]
        public void TheLimitMeansTwoGamesOfRest()
        {
            var (run, annie, garen) = Run();
            annie.Affinity = run.Rules.ObedienceLimit - 1;

            Play(run, PokelolTestData.Annie, win: true);
            Assert.Equal(run.Rules.ObedienceLimit, annie.Affinity);
            Assert.Equal(2, annie.RestLeft);

            var refused = Play(run, PokelolTestData.Annie, win: true);
            Assert.False(refused.Valid);
            Assert.Contains("se repose", refused.InvalidReason);
            Assert.Equal(2, annie.RestLeft);

            Play(run, Garen, win: true);
            Assert.Equal(1, annie.RestLeft);
            Assert.Equal(run.Rules.ObedienceLimit, annie.Affinity);
            Play(run, Garen, win: true);
            Assert.Equal(0, annie.RestLeft);
            Assert.Equal(run.Rules.ObedienceLimit - 1, annie.Affinity);
            Assert.True(Play(run, PokelolTestData.Annie, win: true).Valid);
            Assert.Equal(2, garen.Stats.Games);
        }

        /// <summary>
        /// The only champion of the team never starts resting: nothing else could be played, and the rest would
        /// never end. Once a teammate is there, the next game with it starts the rest.
        /// </summary>
        [Fact]
        public void ALoneChampionDoesNotRest()
        {
            var (run, annie, garen) = Run();
            run.Team.Remove(garen.Uid);
            run.Pc.Add(garen.Uid);
            annie.Affinity = run.Rules.ObedienceLimit - 1;

            Play(run, PokelolTestData.Annie, win: true);
            Assert.Equal(run.Rules.ObedienceLimit, annie.Affinity);
            Assert.Equal(0, annie.RestLeft);
            Assert.True(Play(run, PokelolTestData.Annie, win: true).Valid);

            run.Pc.Remove(garen.Uid);
            run.Team.Add(garen.Uid);
            Assert.True(Play(run, PokelolTestData.Annie, win: true).Valid);
            Assert.Equal(2, annie.RestLeft);
        }

        /// <summary>
        /// A resting champion left alone in the team is played and the game counts; its rest waits for a teammate.
        /// </summary>
        [Fact]
        public void ARestingChampionLeftAloneCanBePlayed()
        {
            var (run, annie, garen) = Run();
            annie.Affinity = run.Rules.ObedienceLimit;
            annie.RestLeft = 2;
            garen.Status = "dead";

            var rec = Play(run, PokelolTestData.Annie, win: true);

            Assert.True(rec.Valid);
            Assert.Equal(2, annie.RestLeft);
            Assert.Equal(1, annie.Stats.Games);
        }

        /// <summary>
        /// Rules saved before 2026-12-12 (no LeaveChances): sad from four games at 0 affinity, gone for sure at ten,
        /// never before.
        /// </summary>
        [Fact]
        public void ANeglectedChampionLeavesAtTen()
        {
            var (run, annie, _) = Run();
            run.Rules.ObedienceLimit = 0;
            run.Rules.NeglectAfter = 4;
            annie.Affinity = 0;
            for (var i = 0; i < 4; i++)
            {
                Play(run, Garen, win: true);
            }

            Assert.True(annie.Sad);
            Assert.Equal("TRISTE 4/10", PokelolRuleBook.LeaveRisks(run, annie).Single().Short);

            for (var i = 0; i < 5; i++)
            {
                Play(run, Garen, win: true);
            }

            Assert.Equal("alive", annie.Status);
            Play(run, Garen, win: true);
            Assert.Equal("gone", annie.Status);
        }

        /// <summary>
        /// Only a run created before the last major version is outdated: a minor version since (the v3) does not flag
        /// the runs already going.
        /// </summary>
        /// <param name="version">Engine version of the run.</param>
        /// <param name="outdated">Whether the run shows as outdated.</param>
        [Theory]
        [InlineData(0, true)]
        [InlineData(PokelolEngine.RulesV2, false)]
        [InlineData(PokelolEngine.RulesV3, false)]
        public void OnlyAMajorVersionOutdatesARun(int version, bool outdated)
        {
            var (run, _, _) = Run(version);

            Assert.Equal(outdated, PokelolEngine.IsOutdated(run));
        }

        /// <summary>
        /// The run is lost once the team has fallen, whatever waits on the PC; an older run goes on while anyone is
        /// left.
        /// </summary>
        /// <param name="version">Engine version of the run.</param>
        /// <param name="over">Whether the run ends.</param>
        [Theory]
        [InlineData(PokelolEngine.RulesV2, true)]
        [InlineData(0, false)]
        public void TheTeamFallingEndsTheRun(int version, bool over)
        {
            var (run, _, garen) = Run(version);
            run.Team.Remove(garen.Uid);
            run.Pc.Add(garen.Uid);

            Play(run, PokelolTestData.Annie, win: false);

            Assert.Equal(over ? "over" : "active", run.Status);
        }

        /// <summary>
        /// The last champion of the team cannot be sent to the PC.
        /// </summary>
        [Fact]
        public void TheTeamKeepsOneChampion()
        {
            var (run, annie, garen) = Run();
            run.TeamChanges = 2;
            PokelolEngine.MoveChampion(run, garen.Uid, "pc", DateTime.UtcNow);

            Assert.Throws<PokelolEngineException>(() => PokelolEngine.MoveChampion(run, annie.Uid, "pc", DateTime.UtcNow));
        }

        /// <summary>
        /// Reaching Challenger wins the run.
        /// </summary>
        [Fact]
        public void ChallengerWinsTheRun()
        {
            var (run, _, _) = Run();
            run.Rank = new PokelolRank { Tier = "GRANDMASTER", Division = "I", Lp = 480 };

            Play(run, PokelolTestData.Annie, win: true, rankAfter: new PokelolRank { Tier = "CHALLENGER", Division = "I", Lp = 520 });

            Assert.Equal("over", run.Status);
            Assert.True(run.Won);
        }

        /// <summary>
        /// A run started at Challenger keeps the tier and counts simulated points: it never ends there.
        /// </summary>
        [Fact]
        public void ARunStartedAtChallengerSimulatesItsPoints()
        {
            var (run, _, _) = Run();
            PokelolEngine.SetRank(run, new PokelolRank { Tier = "CHALLENGER", Division = "I", Lp = 900 }, DateTime.UtcNow);
            Assert.True(run.SimulatedLp);

            var rec = Play(run, PokelolTestData.Annie, win: true, rankAfter: new PokelolRank { Tier = "GRANDMASTER", Division = "I", Lp = 700 });

            Assert.Equal("active", run.Status);
            Assert.Equal("CHALLENGER", run.Rank!.Tier);
            Assert.True(rec.LpDelta > 0);
            Assert.Equal(900 + rec.LpDelta, run.Rank.Lp);
        }

        /// <summary>
        /// The whole page is imposed: the same keystone with other secondary runes breaks the build, the very page
        /// respects it, and an older run still checks the keystone alone.
        /// </summary>
        [Fact]
        public void TheWholeRunePageIsImposed()
        {
            var (run, _, _) = Run();
            var other = Page(perks: new List<int> { 8112, 8126, 8140, 8105, 8226, 8210 }, sub: 8200);

            Assert.True(Play(run, PokelolTestData.Annie, win: true, page: AnniePage).BuildCheck!.Ok);
            var bad = Play(run, PokelolTestData.Annie, win: true, page: other).BuildCheck!;
            Assert.False(bad.Ok);
            Assert.True(bad.BadRunes);

            var (old, _, _) = Run(0);
            Assert.True(Play(old, PokelolTestData.Annie, win: true, page: other).BuildCheck!.Ok);
        }

        /// <summary>
        /// The summoner spells are imposed; an extra one from level 3 allows another.
        /// </summary>
        [Fact]
        public void SummonerSpellsAreImposed()
        {
            var (run, annie, _) = Run();
            annie.Kit.Spells = new List<int> { 4, 14 };

            var bad = Play(run, PokelolTestData.Annie, win: true, spells: new List<int> { 4, 12 }).BuildCheck!;
            Assert.Equal(new List<int> { 12 }, bad.BadSpells);

            annie.Level = 3;
            PokelolEngine.SetExtraSpell(run, annie.Uid, 0, 12, DateTime.UtcNow);
            Assert.True(Play(run, PokelolTestData.Annie, win: true, spells: new List<int> { 4, 12 }).BuildCheck!.Ok);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.SetExtraSpell(run, annie.Uid, 1, 7, DateTime.UtcNow));
        }

        /// <summary>
        /// Spells not known yet are fixed by the next game.
        /// </summary>
        [Fact]
        public void UnknownSpellsAreRecorded()
        {
            var (run, annie, _) = Run();

            Assert.True(Play(run, PokelolTestData.Annie, win: true, spells: new List<int> { 4, 12 }).BuildCheck!.Ok);
            Assert.Equal(new List<int> { 4, 12 }, annie.Kit.Spells);
        }

        /// <summary>
        /// A champion dropped on a kill comes with the summoner spells of the player killed, imposed from its first
        /// game; a drop stored before they were kept gets them back while it has not played.
        /// </summary>
        [Fact]
        public void KillDropKeepsTheVictimsSpells()
        {
            const string ahri = "103";
            var (run, _, _) = Run();
            run.Rules.KillDropChance = 100;
            var game = Game(run, PokelolTestData.Annie, win: true, spells: new List<int> { 4, 14 });
            game.Enemies.Add(new PokelolNormalizedEnemy { ChampionKey = ahri, KillsByMe = 1, Items = AnnieItems.ToList(), Perks = AnniePage, Spells = new List<int> { 4, 12 } });
            PokelolEngine.ApplyGame(run, game, Context());

            var dropped = run.Champions.Single(c => c.Key == ahri);
            Assert.Equal("kill", dropped.Kit.From);
            Assert.Equal(new List<int> { 4, 12 }, dropped.Kit.Spells);

            dropped.Kit.Spells = new List<int>();
            Assert.True(PokelolEngine.RepairKitSpells(run, _ => null));
            Assert.Equal(new List<int> { 4, 12 }, dropped.Kit.Spells);
            Assert.False(PokelolEngine.RepairKitSpells(run, _ => null));
        }

        /// <summary>
        /// An item outside the build held during the game is only a warning, however long: the game is judged on the
        /// items it ends with.
        /// </summary>
        [Fact]
        public void AnItemHeldDuringTheGameOnlyWarns()
        {
            var (run, annie, _) = Run();
            var held = new List<int> { 3118, 4646, 3068 };

            var first = PokelolEngine.CheckLiveItems(run, annie, "EUW1_1", 600, held, PokelolTestData.Catalog)!;
            Assert.Equal(new List<int> { 3068 }, first.Items);
            var later = PokelolEngine.CheckLiveItems(run, annie, "EUW1_1", 1500, held, PokelolTestData.Catalog)!;
            Assert.False(later.Late);
            Assert.Equal(0, later.SecondsLeft);

            var level = annie.Level;
            var rec = Play(run, PokelolTestData.Annie, win: true);
            Assert.True(rec.BuildCheck!.Ok);
            Assert.Empty(rec.BuildCheck.LateItems);
            Assert.True(annie.Level > level);
            Assert.Null(run.LiveCheck);
        }

        /// <summary>
        /// A placement game lost without a round open loses its capture, but no round: even with "retry", nothing is
        /// carried to the next game, the last placement game included.
        /// </summary>
        /// <param name="captureLoss">What a lost capture game does.</param>
        [Theory]
        [InlineData("lost")]
        [InlineData("retry")]
        public void APlacementGameLostWithoutARoundOpensNone(string captureLoss)
        {
            var (run, _, _) = Run();
            run.Rules.CaptureLoss = captureLoss;
            run.Rules.DefeatKills = false;
            run.ValidGames = run.Rules.PlacementGames - 1;
            run.Rounds.Pending = 0;

            var rec = Play(run, PokelolTestData.Annie, win: false);

            Assert.True(rec.Capture);
            Assert.Equal("lost", rec.CaptureResult);
            Assert.Equal(0, run.Rounds.Pending);
            Assert.False(PokelolEngine.NextIsCapture(run));
            Assert.DoesNotContain(run.Journal, l => l.Type == "capture_postponed" || l.Text.Contains("round perdu", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// A placement game lost with a round open still loses or retries that round, as the rules say.
        /// </summary>
        [Fact]
        public void APlacementGameLostWithARoundOpenRetriesIt()
        {
            var (run, _, _) = Run();
            run.Rules.CaptureLoss = "retry";
            run.Rules.DefeatKills = false;
            run.ValidGames = run.Rules.PlacementGames - 1;
            run.Rounds.Pending = 1;

            var rec = Play(run, PokelolTestData.Annie, win: false);

            Assert.Equal("postponed", rec.CaptureResult);
            Assert.Equal(1, run.Rounds.Pending);
            Assert.True(PokelolEngine.NextIsCapture(run));
        }

        /// <summary>
        /// Every placement game is a capture game, even without a round open (a capture game lost before): never an
        /// objective or a double XP game there.
        /// </summary>
        [Fact]
        public void EveryPlacementGameIsACaptureGame()
        {
            var (run, _, _) = Run();
            run.ValidGames = 2;
            run.Rounds.Pending = 0;
            run.NextEvent = new PokelolGameEvent { Kind = "objective", Type = "kills", N = 10, Gold = 100 };

            Assert.True(PokelolEngine.NextIsCapture(run));
            var rec = Play(run, PokelolTestData.Annie, win: true);
            Assert.True(rec.Capture);
            Assert.Equal("capture", rec.Event!.Kind);

            run.ValidGames = run.Rules.PlacementGames;
            run.Rounds.Pending = 0;
            Assert.False(PokelolEngine.NextIsCapture(run));
        }

        /// <summary>
        /// A run read during its placements with an objective planned next gets its capture game instead.
        /// </summary>
        [Fact]
        public void APlacementRunReadPlansItsCaptureGame()
        {
            var (run, _, _) = Run();
            run.ValidGames = 1;
            run.NextEvent = new PokelolGameEvent { Kind = "objective", Type = "kills", N = 10, Gold = 100 };

            PokelolEngine.UpgradeRun(run);

            Assert.Equal("capture", run.NextEvent!.Kind);

            // Past the placements, a double XP or an objective planned before 2026-12-12 is dropped.
            run.ValidGames = run.Rules.PlacementGames;
            run.Rounds.Pending = 0;
            run.NextEvent = new PokelolGameEvent { Kind = "doubleXp" };
            PokelolEngine.UpgradeRun(run);
            Assert.Null(run.NextEvent);
        }

        /// <summary>
        /// A champion on the PC never leaves, even with a PC limit set by an admin: every counted game takes one
        /// affinity point, down to 0 and no lower, and it is never at risk.
        /// </summary>
        [Fact]
        public void APcChampionNeverLeavesAndCoolsDownToZero()
        {
            var (run, _, garen) = Run();
            run.Team.Remove(garen.Uid);
            run.Pc.Add(garen.Uid);
            run.Rules.PcLeaveAfter = 1;
            garen.Affinity = 2;

            Play(run, PokelolTestData.Annie, win: true);
            Assert.Equal(1, garen.Affinity);
            for (var i = 0; i < 4; i++)
            {
                Play(run, PokelolTestData.Annie, win: true);
            }

            Assert.Equal("alive", garen.Status);
            Assert.Contains(garen.Uid, run.Pc);
            Assert.Equal(0, garen.Affinity);
            Assert.False(garen.Sad);
            Assert.Empty(PokelolRuleBook.LeaveRisks(run, garen));
        }

        /// <summary>
        /// The live client's raw champion names, in both the old and the late-2026 form, find the champion; a plain
        /// ID still does, and nothing else is invented.
        /// </summary>
        [Fact]
        public void TheLiveClientsRawChampionNamesAreRead()
        {
            var catalog = new DataDragonCatalog
            {
                Champions = new List<DataDragonChampion>
                {
                    new DataDragonChampion { Id = "Aatrox", Key = "266", Name = "Aatrox" },
                    new DataDragonChampion { Id = "MonkeyKing", Key = "62", Name = "Wukong" },
                },
            };

            Assert.Equal("266", catalog.ChampionById("Character_Aatrox_Name")?.Key);
            Assert.Equal("266", catalog.ChampionById("game_character_displayname_Aatrox")?.Key);
            Assert.Equal("266", catalog.ChampionById("aatrox")?.Key);
            Assert.Equal("62", catalog.ChampionById("Character_MonkeyKing_Name")?.Key);
            Assert.Null(catalog.ChampionById("Character__Name"));
            Assert.Null(catalog.ChampionById(" "));
            Assert.Null(catalog.ChampionById(null));
        }

        /// <summary>
        /// An extra item picked among another mode's copies (a Locket at 2600 gold) becomes the Rift's; another mode's
        /// own item frees its slot. Nothing moves the second time.
        /// </summary>
        [Fact]
        public void ItemsFromAnotherModeAreRepaired()
        {
            var catalog = new DataDragonCatalog
            {
                Version = "test",
                Items = new Dictionary<int, DataDragonItem>
                {
                    [3190] = new DataDragonItem { Id = 3190, Name = "Locket of the Iron Solari", Gold = 2200 },
                    [323190] = new DataDragonItem { Id = 323190, Name = "Locket of the Iron Solari", Gold = 2600, OnSummonersRift = false },
                    [3172] = new DataDragonItem { Id = 3172, Name = "Gunmetal Greaves", Gold = 1100 },
                    [663172] = new DataDragonItem { Id = 663172, Name = "Zephyr", Gold = 2500, OnSummonersRift = false },
                },
            };
            var (run, annie, _) = Run();
            annie.ExtraItems = new List<int> { 323190, 663172 };

            Assert.True(PokelolEngine.RepairRiftItems(run, catalog));
            Assert.Equal(new List<int> { 3190, 0 }, annie.ExtraItems);
            Assert.False(PokelolEngine.RepairRiftItems(run, catalog));
        }

        /// <summary>
        /// The games ahead are announced: capture games for the placements and the open rounds, nothing for the others
        /// (no double XP and no gold objective since 2026-12-12).
        /// </summary>
        [Fact]
        public void TheNextGamesAreAnnounced()
        {
            var (run, _, _) = Run();
            run.Id = 42;
            run.ValidGames = run.Rules.PlacementGames - 2;
            run.Rounds.Pending = 0;

            var placements = PokelolEngine.UpcomingEvents(run, PokelolEngine.UpcomingCount);
            Assert.Equal(PokelolEngine.UpcomingCount, placements.Count);
            Assert.All(placements.Take(2), e => Assert.Equal("capture", e!.Kind));
            Assert.All(placements.Skip(2), Assert.Null);

            run.ValidGames = 20;
            run.Rounds.Pending = 1;
            run.NextEvent = PokelolRuleBook.CaptureEvent();
            var ahead = PokelolEngine.UpcomingEvents(run, 6);
            Assert.Equal("capture", ahead[0]!.Kind);
            Assert.All(ahead.Skip(1), Assert.Null);

            run.Status = "over";
            Assert.Empty(PokelolEngine.UpcomingEvents(run, PokelolEngine.UpcomingCount));
        }

        /// <summary>
        /// A build read with two items the shop sells one of (two Hydras) keeps the first one; the slot fills with the
        /// next game's item.
        /// </summary>
        [Fact]
        public void AnImpossibleBuildKeepsOneItemOfAGroup()
        {
            var (run, annie, _) = Run();
            annie.Kit.Items = new List<int> { 6631, 3074, 3031, 3036, 3094, 3009 };

            PokelolEngine.UpgradeRun(run);

            Assert.Equal(new List<int> { 6631, 3031, 3036, 3094, 3009 }, annie.Kit.Items);

            // Last Whisper holds Lord Dominik's, Mortal Reminder, Black Cleaver and Terminus, which is also a Void item.
            annie.Kit.Items = new List<int> { 3071, 3036, 3033, 3302, 3135, 3009 };

            PokelolEngine.UpgradeRun(run);

            Assert.Equal(new List<int> { 3071, 3135, 3009 }, annie.Kit.Items);
        }

        /// <summary>
        /// A damage support archetype on a build without the support quest item (a kill drop whose victim had not
        /// finished it) becomes the damage the build deals; a build without items keeps it.
        /// </summary>
        [Fact]
        public void ADamageSupportNeedsTheSupportItem()
        {
            var (run, annie, garen) = Run();
            annie.Build = "Support AP";
            garen.Build = "Support AD";
            garen.Kit = new PokelolKit { From = "archetype", Recorded = true };

            Assert.True(PokelolEngine.RepairSupportArchetypes(run, PokelolTestData.Catalog));
            Assert.Equal("AP", annie.Build);
            Assert.Equal("Support AD", garen.Build);
            Assert.False(PokelolEngine.RepairSupportArchetypes(run, PokelolTestData.Catalog));

            annie.Build = "Support AP";
            annie.Kit.Items = new List<int> { 3871, 3118, 4646, 4645, 3020, 3116 };
            Assert.False(PokelolEngine.RepairSupportArchetypes(run, PokelolTestData.Catalog));
            Assert.Equal("Support AP", annie.Build);
        }

        /// <summary>
        /// An item changed in time clears the warning.
        /// </summary>
        [Fact]
        public void AnItemChangedInTimeIsForgiven()
        {
            var (run, annie, _) = Run();
            PokelolEngine.CheckLiveItems(run, annie, "EUW1_1", 600, new List<int> { 3118, 3068 }, PokelolTestData.Catalog);

            Assert.Null(PokelolEngine.CheckLiveItems(run, annie, "EUW1_1", 690, new List<int> { 3118, 4646 }, PokelolTestData.Catalog));
            Assert.True(Play(run, PokelolTestData.Annie, win: true).BuildCheck!.Ok);
        }

        /// <summary>
        /// A run set aside takes no game; taken back, it ignores the games played meanwhile.
        /// </summary>
        [Fact]
        public void ARunSetAsideTakesNoGame()
        {
            var (run, _, _) = Run();
            run.StartedOn = DateTime.UtcNow.AddHours(-1);
            PokelolEngine.ParkRun(run, DateTime.UtcNow);
            Assert.Equal("parked", run.Status);
            Assert.Equal("run inactive", PokelolEngine.ApplyGame(run, Game(run, PokelolTestData.Annie, true), Context()).Skipped);

            var meanwhile = Game(run, PokelolTestData.Annie, true);
            meanwhile.EndedOn = DateTime.UtcNow.AddMinutes(-5);
            PokelolEngine.ActivateRun(run, DateTime.UtcNow.AddMinutes(-1));
            Assert.Equal("active", run.Status);
            Assert.Equal("run mise de côté", PokelolEngine.ApplyGame(run, meanwhile, Context()).Skipped);
        }

        /// <summary>
        /// A run read from before: its whims calm down one point under the limit, and the PC lets everyone stay.
        /// </summary>
        [Fact]
        public void AnOlderRunIsUpgradedOnRead()
        {
            var (run, annie, _) = Run(0);
            run.Upgrades.Clear();
            run.Rules.PcLeaveAfter = 20;
            annie.Affinity = run.Rules.ObedienceLimit;
            annie.Whim = "Tank";

            PokelolEngine.UpgradeRun(run);

            Assert.Null(annie.Whim);
            Assert.Equal(run.Rules.ObedienceLimit - 1, annie.Affinity);
            Assert.Equal(0, run.Rules.PcLeaveAfter);

            run.Rules.PcLeaveAfter = 15;
            PokelolEngine.UpgradeRun(run);
            Assert.Equal(15, run.Rules.PcLeaveAfter);
        }

        private static PokelolRunePage Page(List<int> perks, int sub) => new PokelolRunePage
        {
            Keystone = perks[0],
            Primary = AnniePage.Primary,
            Sub = sub,
            Perks = perks,
            Shards = AnniePage.Shards.ToList(),
        };

        private static (PokelolRunState Run, PokelolChampion Annie, PokelolChampion Garen) Run(int version = PokelolEngine.CurrentVersion)
        {
            var rules = new PokelolRules();
            PokelolChampion Champion(string uid, string key, string name) => new PokelolChampion
            {
                Uid = uid,
                ChampionId = name,
                Key = key,
                Name = name,
                Level = 1,
                Build = "AP",
                Affinity = rules.AffinityStart,
                Kit = new PokelolKit { Items = AnnieItems.ToList(), Keystone = AnniePage.Keystone, Page = AnniePage, From = "opgg", Recorded = true },
            };

            var annie = Champion("c1", PokelolTestData.Annie, "Annie");
            var garen = Champion("c2", Garen, "Garen");
            var run = new PokelolRunState
            {
                Id = 1,
                PlayerId = 7,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Rules = rules,
                Version = version,
                Upgrades = new List<string> { "pc-free" },
                Champions = new List<PokelolChampion> { annie, garen },
                Team = new List<string> { annie.Uid, garen.Uid },
            };
            return (run, annie, garen);
        }

        private static PokelolContext Context() => new PokelolContext { Catalog = PokelolTestData.Catalog, Now = DateTime.UtcNow };

        private static PokelolNormalizedGame Game(PokelolRunState run, string key, bool win, PokelolRunePage? page = null, List<int>? spells = null, PokelolRank? rankAfter = null) => new PokelolNormalizedGame
        {
            GameId = $"EUW1_{run.Games.Count + 1}",
            MatchId = $"EUW1_{run.Games.Count + 1}",
            QueueId = 420,
            EndedOn = DateTime.UtcNow,
            Duration = 1800,
            RankAfter = rankAfter,
            Me = new PokelolNormalizedPlayer
            {
                ChampionKey = key,
                Win = win,
                Items = AnnieItems.ToList(),
                Perks = page ?? AnniePage,
                Spells = spells ?? new List<int>(),
            },
        };

        private static PokelolGameRecord Play(PokelolRunState run, string key, bool win, PokelolRunePage? page = null, List<int>? spells = null, PokelolRank? rankAfter = null)
        {
            PokelolEngine.ApplyGame(run, Game(run, key, win, page, spells, rankAfter), Context());
            return run.Games.Last();
        }
    }
}
