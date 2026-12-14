// <copyright file="PokelolRunePagesTests.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.Tests.LeagueOfLegends.Pokelol
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Application.LeagueOfLegends.Pokelol.Services;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;
    using Xunit;

    /// <summary>
    /// A rune page League accepts, the level 2 change of runes and the level 3 second page (whole pages from rules
    /// version 2) and an admin's edit of a page.
    /// </summary>
    public class PokelolRunePagesTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 12, 20, 0, 0, DateTimeKind.Utc);

        private static readonly List<DataDragonRuneTree> Trees = new List<DataDragonRuneTree>
        {
            Tree(8100, "Domination", new[] { 8112, 8128, 9923 }, new[] { 8126, 8139, 8143 }, new[] { 8137, 8140, 8141 }, new[] { 8135, 8105, 8106 }),
            Tree(8200, "Sorcellerie", new[] { 8214, 8229, 8230 }, new[] { 8224, 8226, 8275 }, new[] { 8210, 8234, 8233 }, new[] { 8237, 8232, 8236 }),
            Tree(8400, "Volonté", new[] { 8437, 8439, 8465 }, new[] { 8446, 8463, 8401 }, new[] { 8429, 8444, 8473 }, new[] { 8451, 8453, 8242 }),
        };

        /// <summary>
        /// A page as League builds it passes; the secondary runes may come in any order and are stored by row.
        /// </summary>
        [Fact]
        public void AValidPageIsAccepted()
        {
            var page = Resolve(8100);
            page.Perks = new List<int> { 8437, 8446, 8429, 8451, 8143, 8126 };
            Assert.Equal("Domination : les deux runes secondaires viennent de deux rangées différentes.", PokelolRunePages.Problem(page, Trees));

            page.Perks = new List<int> { 8437, 8446, 8429, 8451, 8106, 8126 };
            Assert.Null(PokelolRunePages.Problem(page, Trees));
            Assert.Equal(new List<int> { 8437, 8446, 8429, 8451, 8126, 8106 }, PokelolRunePages.Ordered(page, Trees).Perks);
        }

        /// <summary>
        /// What League refuses is refused, with the reason.
        /// </summary>
        /// <param name="change">The mistake.</param>
        /// <param name="reason">Part of the reason given.</param>
        [Theory]
        [InlineData("keystone-elsewhere", "La rune majeure vient de l’arbre principal")]
        [InlineData("same-tree", "différent de l’arbre principal")]
        [InlineData("old-tree-runes", "une rune par rangée")]
        [InlineData("two-in-a-row", "Volonté : une rune par rangée")]
        [InlineData("secondary-elsewhere", "viennent de l’arbre Domination")]
        [InlineData("bad-shard", "Fragment 3")]
        [InlineData("five-perks", "Une page compte")]
        public void AnImpossiblePageIsRefused(string change, string reason)
        {
            var page = Resolve(8100);
            switch (change)
            {
                case "keystone-elsewhere":
                    page.Keystone = 8112;
                    page.Perks[0] = 8112;
                    break;
                case "same-tree":
                    page.Sub = 8400;
                    break;
                case "old-tree-runes":
                    // The bug this rule closes: Inspiration's runes kept under a new Resolve keystone.
                    page.Perks = new List<int> { 8437, 8224, 8210, 8237, 8126, 8137 };
                    break;
                case "two-in-a-row":
                    page.Perks = new List<int> { 8437, 8446, 8463, 8451, 8126, 8137 };
                    break;
                case "secondary-elsewhere":
                    page.Perks = new List<int> { 8437, 8446, 8429, 8451, 8224, 8137 };
                    break;
                case "bad-shard":
                    page.Shards = new List<int> { 5008, 5008, 5008 };
                    break;
                default:
                    page.Perks.RemoveAt(5);
                    break;
            }

            Assert.Contains(reason, PokelolRunePages.Problem(page, Trees));
        }

        /// <summary>
        /// From rules version 2, the level 2 change replaces the whole page, once, and only with a valid one.
        /// </summary>
        [Fact]
        public void TheLevelTwoChangeTakesTheWholePage()
        {
            var (run, c) = Run(PokelolEngine.RulesV2);
            var keystoneOnly = Assert.Throws<PokelolEngineException>(() => PokelolEngine.ChangeKeystone(run, c.Uid, 8437, null, Catalog(), Now));
            Assert.Contains("page de runes entière", keystoneOnly.Message);

            var broken = Resolve(8100);
            broken.Perks = new List<int> { 8437, 8224, 8210, 8237, 8126, 8137 };
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.ChangeKeystone(run, c.Uid, 0, broken, Catalog(), Now));
            Assert.False(c.PerksUsed.Runes);

            PokelolEngine.ChangeKeystone(run, c.Uid, 0, Resolve(8100), Catalog(), Now);
            Assert.Equal(8437, c.Kit.Keystone);
            Assert.Equal(8400, c.Kit.Page!.Primary);
            Assert.Equal(new List<int> { 8437, 8446, 8429, 8451, 8126, 8137 }, c.Kit.Page.Perks);
            Assert.True(c.PerksUsed.Runes);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.ChangeKeystone(run, c.Uid, 0, Resolve(8200), Catalog(), Now));
        }

        /// <summary>
        /// The level 3 addition is a whole second page from rules version 2, kept beside the first one; a version 1 run
        /// still allows a second keystone alone.
        /// </summary>
        [Fact]
        public void TheLevelThreeAdditionIsASecondWholePage()
        {
            var (run, c) = Run(PokelolEngine.RulesV2);
            c.Level = 3;
            var keystoneOnly = Assert.Throws<PokelolEngineException>(() => PokelolEngine.SetExtraKeystone(run, c.Uid, 8437, null, Catalog(), Now));
            Assert.Contains("page de runes entière", keystoneOnly.Message);

            PokelolEngine.SetExtraKeystone(run, c.Uid, 0, Resolve(8100), Catalog(), Now);
            Assert.Equal(8437, c.ExtraKeystone);
            Assert.Equal(new List<int> { 8437, 8446, 8429, 8451, 8126, 8137 }, c.ExtraPage!.Perks);
            Assert.Equal(8351, c.Kit.Page!.Keystone);
            Assert.Throws<PokelolEngineException>(() => PokelolEngine.SetExtraKeystone(run, c.Uid, 0, Resolve(8200), Catalog(), Now));

            var (same, sc) = Run(PokelolEngine.RulesV2);
            sc.Level = 3;
            sc.Kit = new PokelolKit { Keystone = 8437, Page = PokelolRunePages.Ordered(Resolve(8100), Trees) };
            var reordered = Resolve(8100);
            reordered.Perks = new List<int> { 8437, 8446, 8429, 8451, 8137, 8126 };
            Assert.NotEqual(reordered.Perks, sc.Kit.Page.Perks);
            var duplicate = Assert.Throws<PokelolEngineException>(() => PokelolEngine.SetExtraKeystone(same, sc.Uid, 0, reordered, Catalog(), Now));
            Assert.Contains("déjà la tienne", duplicate.Message);
            Assert.Null(sc.ExtraKeystone);

            var (old, oc) = Run(1);
            oc.Level = 3;
            PokelolEngine.SetExtraKeystone(old, oc.Uid, 8437, null, Catalog(), Now);
            Assert.Equal(8437, oc.ExtraKeystone);
            Assert.Null(oc.ExtraPage);
        }

        /// <summary>
        /// A version 1 run imposes the keystone alone: the change still takes a keystone.
        /// </summary>
        [Fact]
        public void AVersionOneRunChangesTheKeystoneAlone()
        {
            var (run, c) = Run(1);
            PokelolEngine.ChangeKeystone(run, c.Uid, 8437, null, Catalog(), Now);
            Assert.Equal(8437, c.Kit.Keystone);
        }

        /// <summary>
        /// An admin's edit is refused when it changes a page into one League refuses, not for a page it leaves alone.
        /// </summary>
        [Fact]
        public void AnAdminEditChecksTheChangedPages()
        {
            var (stored, _) = Run(PokelolEngine.RulesV2);
            stored.Champions[0].Kit.Page = Inspiration();
            var untouched = Copy(stored);
            PokelolAdminEdits.Settle(stored, untouched, null, Now, Trees);

            var edited = Copy(stored);
            edited.Champions[0].Kit.Keystone = 8437;
            edited.Champions[0].Kit.Page!.Keystone = 8437;
            edited.Champions[0].Kit.Page!.Perks[0] = 8437;
            var error = Assert.Throws<PokelolEngineException>(() => PokelolAdminEdits.Settle(stored, edited, null, Now, Trees));
            Assert.Contains("Annie, page de runes", error.Message);

            var fixedPage = Copy(stored);
            fixedPage.Champions[0].Kit.Keystone = 8437;
            fixedPage.Champions[0].Kit.Page = Resolve(8100);
            PokelolAdminEdits.Settle(stored, fixedPage, null, Now, Trees);
        }

        /// <summary>
        /// An admin's edit of the level 3 second page is checked like the others: a page League accepts, whose keystone
        /// is the second keystone, even when only that keystone changes; an old second page left alone is not judged.
        /// </summary>
        [Fact]
        public void AnAdminEditChecksTheSecondPage()
        {
            var (stored, _) = Run(PokelolEngine.RulesV2);
            stored.Champions[0].Level = 3;
            stored.Champions[0].ExtraPage = Inspiration();
            stored.Champions[0].ExtraKeystone = 8351;
            PokelolAdminEdits.Settle(stored, Copy(stored), null, Now, Trees);

            var broken = Copy(stored);
            broken.Champions[0].ExtraPage = Resolve(8100);
            broken.Champions[0].ExtraPage!.Perks = new List<int> { 8437, 8224, 8210, 8237, 8126, 8137 };
            broken.Champions[0].ExtraKeystone = 8437;
            Assert.Contains("Annie, 2e page de runes", Assert.Throws<PokelolEngineException>(() => PokelolAdminEdits.Settle(stored, broken, null, Now, Trees)).Message);

            var valid = Copy(stored);
            valid.Champions[0].ExtraPage = Resolve(8100);
            valid.Champions[0].ExtraKeystone = 8437;
            PokelolAdminEdits.Settle(stored, valid, null, Now, Trees);

            var keystoneAlone = Copy(valid);
            keystoneAlone.Champions[0].ExtraKeystone = 8351;
            Assert.Contains("2e rune majeure", Assert.Throws<PokelolEngineException>(() => PokelolAdminEdits.Settle(valid, keystoneAlone, null, Now, Trees)).Message);
        }

        private static PokelolRunePage Resolve(int sub) => new PokelolRunePage
        {
            Keystone = 8437,
            Primary = 8400,
            Sub = sub,
            Perks = sub == 8100 ? new List<int> { 8437, 8446, 8429, 8451, 8137, 8126 } : new List<int> { 8437, 8446, 8429, 8451, 8224, 8210 },
            Shards = new List<int> { 5008, 5010, 5011 },
        };

        // Not a real tree of the catalog above: a page left from before, kept as it was.
        private static PokelolRunePage Inspiration() => new PokelolRunePage
        {
            Keystone = 8351,
            Primary = 8300,
            Sub = 8200,
            Perks = new List<int> { 8351, 8306, 8345, 8347, 8224, 8210 },
            Shards = new List<int> { 5008, 5008, 5001 },
        };

        private static DataDragonCatalog Catalog() => new DataDragonCatalog { Runes = Trees };

        private static (PokelolRunState Run, PokelolChampion Champion) Run(int version)
        {
            var annie = new PokelolChampion
            {
                Uid = "c1",
                Key = PokelolTestData.Annie,
                ChampionId = "Annie",
                Name = "Annie",
                Status = "alive",
                Level = 2,
                Kit = new PokelolKit { Keystone = 8351, Page = Inspiration() },
            };
            var run = new PokelolRunState
            {
                Id = 1,
                PlayerId = 7,
                Number = 1,
                Mode = "solo",
                Status = "active",
                Version = version,
                Champions = new List<PokelolChampion> { annie },
                Team = new List<string> { annie.Uid },
            };
            return (run, annie);
        }

        private static PokelolRunState Copy(PokelolRunState run) => PokelolJson.ReadRun(PokelolJson.Write(run));

        private static DataDragonRuneTree Tree(int id, string name, int[] keystones, params int[][] rows) => new DataDragonRuneTree
        {
            Id = id,
            Name = name,
            Keystones = keystones.Select(k => new DataDragonRune { Id = k }).ToList(),
            Minors = rows.SelectMany(r => r).Select(k => new DataDragonRune { Id = k }).ToList(),
            Rows = rows.Select(r => r.ToList()).ToList(),
        };
    }
}
