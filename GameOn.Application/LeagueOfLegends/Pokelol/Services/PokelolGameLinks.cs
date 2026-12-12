// <copyright file="PokelolGameLinks.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Domain;

    /// <summary>
    /// Which PokeLoL runs recorded which crew games. A run keeps its games in its document, so the link is read from
    /// the runs that could hold them: the accounts that played those games, open while they were played.
    /// </summary>
    public static class PokelolGameLinks
    {
        /// <summary>
        /// The most match IDs one request may ask about: a page of history is far below it.
        /// </summary>
        public const int MaxMatchIds = 50;

        /// <summary>
        /// The match IDs worth looking up: trimmed, distinct, of a plausible length, at most <see cref="MaxMatchIds"/>.
        /// </summary>
        /// <param name="matchIds">Match IDs as asked.</param>
        /// <returns>The match IDs, in the order asked.</returns>
        public static List<string> Clean(IEnumerable<string>? matchIds)
            => (matchIds ?? Enumerable.Empty<string>())
                .SelectMany(x => (x ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Where(x => x.Length is > 0 and <= 40)
                .Distinct(StringComparer.Ordinal)
                .Take(MaxMatchIds)
                .ToList();

        /// <summary>
        /// The links between games and runs, in the order the match IDs were asked, then by run.
        /// </summary>
        /// <param name="matchIds">Match IDs asked about.</param>
        /// <param name="runs">Candidate runs with their documents (any run that holds none of the games is skipped).</param>
        /// <param name="teams">Each tracked account's team, by match ID and player ID.</param>
        /// <returns>The links.</returns>
        public static List<PokelolGameLinkDto> Build(
            IReadOnlyList<string> matchIds,
            IEnumerable<(PokelolRun Entity, PokelolRunState State)> runs,
            IReadOnlyDictionary<(string MatchId, int PlayerId), int> teams)
        {
            var order = matchIds.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index, StringComparer.Ordinal);
            var links = new List<PokelolGameLinkDto>();
            foreach (var (entity, state) in runs)
            {
                foreach (var game in state.Games.Where(g => !string.IsNullOrEmpty(g.MatchId) && order.ContainsKey(g.MatchId)))
                {
                    links.Add(new PokelolGameLinkDto
                    {
                        MatchId = game.MatchId,
                        PlayerId = entity.PlayerId,
                        TeamId = teams.TryGetValue((game.MatchId, entity.PlayerId), out var team) ? team : null,
                        RunId = entity.Id,
                        Number = state.Number,
                        Mode = state.Mode,
                        Status = state.Status,
                        Player = PokelolRunViews.PlayerRef(entity.Player),
                        Nickname = state.Champions.FirstOrDefault(c => game.Uid is not null && c.Uid == game.Uid)?.Nickname ?? string.Empty,
                        Game = game,
                    });
                }
            }

            return links.OrderBy(x => order[x.MatchId]).ThenBy(x => x.RunId).ToList();
        }
    }
}
