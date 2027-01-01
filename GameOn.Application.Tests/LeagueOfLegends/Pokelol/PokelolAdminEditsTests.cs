// <copyright file="PokelolAdminEditsTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using Xunit;

    /// <summary>
    /// An admin's edit of a run: what is checked, and what follows from it.
    /// </summary>
    public class PokelolAdminEditsTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 12, 20, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// The identity stays the stored run's, a champion added by hand moves the ID counter past it, a run reopened
        /// loses its end date, and the journal says an admin went through, with the reason.
        /// </summary>
        [Fact]
        public void AnEditKeepsTheRunsIdentityAndIsJournaled()
        {
            var stored = Run();
            var edited = Run();
            edited.Id = 999;
            edited.Number = 42;
            edited.Status = "active";
            edited.EndedOn = Now.AddDays(-1);
            edited.Champions.Add(Champion("c17", "103", "Ahri"));
            edited.Pc.Add("c17");

            PokelolAdminEdits.Settle(stored, edited, "  Mel aurait dû monter niveau 2  ", Now);

            Assert.Equal(stored.Id, edited.Id);
            Assert.Equal(stored.Number, edited.Number);
            Assert.Equal(17, edited.Seq);
            Assert.Null(edited.EndedOn);
            var entry = Assert.Single(edited.Journal);
            Assert.Equal("admin", entry.Type);
            Assert.Equal("Run modifiée par un admin : Mel aurait dû monter niveau 2", entry.Text);
            Assert.Equal(edited.EventSeq, entry.Id);
        }

        /// <summary>
        /// The revision follows the document, not the date the run was written.
        /// </summary>
        [Fact]
        public void TheRevisionFollowsTheDocument()
        {
            Assert.Equal(PokelolAdminEdits.Revision("{\"gold\":1}"), PokelolAdminEdits.Revision("{\"gold\":1}"));
            Assert.NotEqual(PokelolAdminEdits.Revision("{\"gold\":1}"), PokelolAdminEdits.Revision("{\"gold\":2}"));
            Assert.Equal(16, PokelolAdminEdits.Revision(string.Empty).Length);
        }

        /// <summary>
        /// A run ended by hand gets an end date.
        /// </summary>
        [Fact]
        public void ARunEndedByHandGetsAnEndDate()
        {
            var edited = Run();
            edited.Status = "abandoned";
            PokelolAdminEdits.Settle(Run(), edited, null, Now);
            Assert.Equal(Now, edited.EndedOn);
            Assert.Equal("Run modifiée par un admin", edited.Journal.Single().Text);
        }

        /// <summary>
        /// The places bought before the shop stopped selling them count in the team's size.
        /// </summary>
        [Fact]
        public void ATeamMayFillThePlacesItBought()
        {
            var edited = Run();
            edited.Rules.TeamSize = edited.Team.Count;
            edited.Champions.Add(Champion("c17", "103", "Ahri"));
            edited.Team.Add("c17");
            Assert.Throws<PokelolEngineException>(() => PokelolAdminEdits.Settle(Run(), edited, null, Now));

            edited.SlotsBought = 1;
            PokelolAdminEdits.Settle(Run(), edited, null, Now);
            Assert.Contains("c17", edited.Team);
        }

        /// <summary>
        /// What the engine could not read back is refused with a French reason.
        /// </summary>
        /// <param name="broken">What is broken.</param>
        [Theory]
        [InlineData("mode")]
        [InlineData("version")]
        [InlineData("status")]
        [InlineData("duplicate")]
        [InlineData("unknown-in-team")]
        [InlineData("team-and-pc")]
        [InlineData("level")]
        [InlineData("half-level")]
        [InlineData("team-size")]
        [InlineData("gold")]
        [InlineData("held-unknown")]
        [InlineData("held-dead")]
        [InlineData("path")]
        [InlineData("crossroads")]
        [InlineData("merchant")]
        public void ADocumentTheEngineCannotReadIsRefused(string broken)
        {
            var edited = Run();
            switch (broken)
            {
                case "mode": edited.Mode = "flex"; break;
                case "version": edited.Version = PokelolEngine.RulesV6; break;
                case "status": edited.Status = "won"; break;
                case "duplicate": edited.Champions.Add(Champion("c1", "1", "Annie")); break;
                case "unknown-in-team": edited.Team.Add("c99"); break;
                case "team-and-pc": edited.Pc.Add("c1"); break;
                case "level": edited.Champions[0].Level = edited.Rules.MaxLevel + 1; break;
                case "half-level": (edited.Champions[0].Level, edited.Champions[0].HalfLevel) = (edited.Rules.MaxLevel, true); break;
                case "team-size": edited.Rules.TeamSize = 0; break;
                case "gold": edited.Gold = -5; break;
                case "held-unknown": edited.Champions[0].Held = new PokelolHeldItem { Id = "potion" }; break;
                case "held-dead": (edited.Champions[0].Status, edited.Champions[0].Held) = ("dead", new PokelolHeldItem { Id = "leftovers" }); break;
                case "path": edited.Path = new PokelolPath { Kind = "dojo", Left = 0 }; break;
                case "crossroads": edited.Crossroads = new PokelolCrossroads { Paths = { "dojo", "shortcut" } }; break;
                case "merchant": edited.Merchant = new PokelolMerchant { Left = 3, Offers = { new PokelolOffer { Item = "slot", Price = 100 } } }; break;
            }

            var error = Assert.Throws<PokelolEngineException>(() => PokelolAdminEdits.Settle(Run(), edited, null, Now));
            Assert.False(string.IsNullOrWhiteSpace(error.Message));
        }

        private static PokelolRunState Run()
        {
            var mel = Champion("c1", "800", "Mel");
            return new PokelolRunState
            {
                Id = 7,
                PlayerId = 50,
                Number = 5,
                Mode = "solo",
                Status = "over",
                Seq = 3,
                Champions = new List<PokelolChampion> { mel },
                Team = new List<string> { "c1" },
            };
        }

        private static PokelolChampion Champion(string uid, string key, string name)
            => new PokelolChampion { Uid = uid, Key = key, ChampionId = name, Name = name, Status = "alive", Level = 1, Kit = new PokelolKit() };
    }
}
