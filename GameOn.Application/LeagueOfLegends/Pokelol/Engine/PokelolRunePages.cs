// <copyright file="PokelolRunePages.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.External.DataDragon.Models;

    /// <summary>
    /// What League accepts as a rune page: a keystone and one rune per row of its tree, a different secondary tree
    /// with two runes from two of its rows, and one stat shard per row. Perks read in the client's order: the
    /// keystone, the primary tree's three rows, then the secondary tree's two runes by row.
    /// </summary>
    public static class PokelolRunePages
    {
        /// <summary>
        /// The stat shards, row by row: offence, flex, defence. Data Dragon does not list them.
        /// </summary>
        public static readonly IReadOnlyList<IReadOnlyList<int>> ShardRows = new List<IReadOnlyList<int>>
        {
            new List<int> { 5008, 5005, 5007 },
            new List<int> { 5008, 5010, 5001 },
            new List<int> { 5011, 5013, 5001 },
        };

        /// <summary>
        /// Why League would refuse a page, in French.
        /// </summary>
        /// <param name="page">The page.</param>
        /// <param name="trees">The rune trees of the catalog.</param>
        /// <returns>The reason, null when the page is valid.</returns>
        public static string? Problem(PokelolRunePage? page, IReadOnlyList<DataDragonRuneTree> trees)
        {
            if (page is null)
            {
                return "Page de runes manquante.";
            }

            var main = trees.FirstOrDefault(t => t.Id == page.Primary);
            if (main is null)
            {
                return "Arbre principal inconnu.";
            }

            if (page.Keystone is null || main.Keystones.All(k => k.Id != page.Keystone))
            {
                return $"La rune majeure vient de l’arbre principal ({main.Name}).";
            }

            var sub = trees.FirstOrDefault(t => t.Id == page.Sub);
            if (sub is null)
            {
                return "Arbre secondaire inconnu.";
            }

            if (sub.Id == main.Id)
            {
                return "L’arbre secondaire est différent de l’arbre principal.";
            }

            if (page.Perks.Count != 6 || page.Perks[0] != page.Keystone)
            {
                return "Une page compte la rune majeure, trois runes de l’arbre principal et deux de l’arbre secondaire.";
            }

            for (var row = 0; row < 3; row++)
            {
                if (main.Rows.Count < 3 || !main.Rows[row].Contains(page.Perks[1 + row]))
                {
                    return $"{main.Name} : une rune par rangée (rangée {row + 1} manquante).";
                }
            }

            var subRows = page.Perks.Skip(4).Select(id => RowOf(sub, id)).ToList();
            if (subRows.Any(r => r < 0))
            {
                return $"Les deux runes secondaires viennent de l’arbre {sub.Name}.";
            }

            if (subRows[0] == subRows[1])
            {
                return $"{sub.Name} : les deux runes secondaires viennent de deux rangées différentes.";
            }

            if (page.Shards.Count != 3)
            {
                return "Une page compte trois fragments, un par rangée.";
            }

            for (var row = 0; row < 3; row++)
            {
                if (!ShardRows[row].Contains(page.Shards[row]))
                {
                    return $"Fragment {row + 1} : impossible à cette rangée.";
                }
            }

            return null;
        }

        /// <summary>
        /// A copy of a valid page in the client's order: the secondary runes by row.
        /// </summary>
        /// <param name="page">A page <see cref="Problem"/> accepts.</param>
        /// <param name="trees">The rune trees of the catalog.</param>
        /// <returns>The copy.</returns>
        public static PokelolRunePage Ordered(PokelolRunePage page, IReadOnlyList<DataDragonRuneTree> trees)
        {
            var sub = trees.First(t => t.Id == page.Sub);
            return new PokelolRunePage
            {
                Keystone = page.Keystone,
                Primary = page.Primary,
                Sub = page.Sub,
                Perks = page.Perks.Take(4).Concat(page.Perks.Skip(4).OrderBy(id => RowOf(sub, id))).ToList(),
                Shards = page.Shards.ToList(),
            };
        }

        /// <summary>
        /// Whether two pages are the same for League: same trees, same keystone, the same runes in each tree in any
        /// order and the same shards.
        /// </summary>
        /// <param name="page">A page.</param>
        /// <param name="other">Another page, or null.</param>
        /// <returns>True when both pages play the same.</returns>
        public static bool Same(PokelolRunePage page, PokelolRunePage? other)
            => other is not null
                && page.Keystone == other.Keystone
                && page.Primary == other.Primary
                && page.Sub == other.Sub
                && page.Perks.Skip(1).Take(3).ToHashSet().SetEquals(other.Perks.Skip(1).Take(3))
                && page.Perks.Skip(4).ToHashSet().SetEquals(other.Perks.Skip(4))
                && page.Shards.SequenceEqual(other.Shards);

        private static int RowOf(DataDragonRuneTree tree, int id) => tree.Rows.FindIndex(row => row.Contains(id));
    }
}
