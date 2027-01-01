// <copyright file="PokelolTradeViews.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Common.Interfaces;
    using GameOn.Domain;
    using Microsoft.EntityFrameworkCore;

    /// <summary>
    /// What the run page shows of trades: a run's offers, and a champion as an offer shows it.
    /// </summary>
    public static class PokelolTradeViews
    {
        /// <summary>
        /// How long an answered offer stays on the run page, so the player who made it sees the answer.
        /// </summary>
        public static readonly TimeSpan AnsweredKept = TimeSpan.FromDays(3);

        /// <summary>
        /// A champion as a trade shows it.
        /// </summary>
        /// <param name="run">Its run.</param>
        /// <param name="c">The champion.</param>
        /// <returns>What the trade shows of it.</returns>
        public static PokelolTradeChampionDto Champion(PokelolRunState run, PokelolChampion c) => new PokelolTradeChampionDto
        {
            Uid = c.Uid,
            Key = c.Key,
            ChampionId = c.ChampionId,
            Name = c.Name,
            Nickname = c.Nickname,
            SkinNum = c.SkinNum,
            Level = c.Level,
            HalfLevel = c.HalfLevel,
            Shiny = c.Shiny,
            Build = c.Build,
            Hp = c.Hp,
            Ailment = c.Ailment,
            EvolutionStage = c.EvolutionStage,
            Place = c.Status == "traded" ? "traded" : run.Team.Contains(c.Uid) ? "team" : "pc",
        };

        /// <summary>
        /// A run's offers, as its owner sees them: the pending ones, made or received, with why one cannot be accepted
        /// now, then those answered lately.
        /// </summary>
        /// <param name="context">Database context.</param>
        /// <param name="run">The run.</param>
        /// <param name="player">Its player.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The offers, latest first.</returns>
        public static async Task<List<PokelolTradeDto>> ForRun(IApplicationDbContext context, PokelolRunState run, Player player, CancellationToken cancellationToken)
        {
            var since = DateTime.UtcNow - AnsweredKept;
            var trades = await context.PokelolTrades
                .AsNoTracking()
                .Where(t => (t.FromRunId == run.Id || t.ToRunId == run.Id) && (t.Status == "pending" || t.ResolvedOn >= since))
                .OrderByDescending(t => t.CreatedOn)
                .Take(20)
                .ToListAsync(cancellationToken);
            if (trades.Count == 0)
            {
                return new List<PokelolTradeDto>();
            }

            var otherIds = trades.Select(t => t.FromRunId == run.Id ? t.ToRunId : t.FromRunId).Distinct().ToList();
            var others = (await context.PokelolRuns
                .AsNoTracking()
                .Include(r => r.Player)
                .Where(r => otherIds.Contains(r.Id))
                .ToListAsync(cancellationToken))
                .ToDictionary(r => r.Id, r => (Entity: r, Run: PokelolRunService.Read(r)));

            var result = new List<PokelolTradeDto>();
            foreach (var t in trades)
            {
                var incoming = t.ToRunId == run.Id;
                if (!others.TryGetValue(incoming ? t.FromRunId : t.ToRunId, out var other))
                {
                    continue;
                }

                var (myUid, myGold, theirUid, theirGold) = incoming ? (t.ToUid, t.ToGold, t.FromUid, t.FromGold) : (t.FromUid, t.FromGold, t.ToUid, t.ToGold);
                var mine = PokelolEngine.GetChamp(run, myUid);
                var theirs = PokelolEngine.GetChamp(other.Run, theirUid);
                result.Add(new PokelolTradeDto
                {
                    Id = t.Id,
                    Status = t.Status,
                    Incoming = incoming,
                    CreatedOn = t.CreatedOn,
                    ResolvedOn = t.ResolvedOn,
                    Gives = mine is null ? null : Champion(run, mine),
                    GivesGold = myGold,
                    Gets = theirs is null ? null : Champion(other.Run, theirs),
                    GetsGold = theirGold,
                    OtherRunId = other.Entity.Id,
                    OtherRunNumber = other.Entity.Number,
                    OtherPlayer = PokelolRunViews.PlayerRef(other.Entity.Player),
                    Problem = t.Status == "pending" ? Problem(t, incoming, run, player, other.Run, other.Entity.Player) : null,
                });
            }

            return result;
        }

        private static string? Problem(PokelolTrade t, bool incoming, PokelolRunState run, Player player, PokelolRunState other, Player otherPlayer)
        {
            var (from, fromWho, to, toWho) = incoming ? (other, otherPlayer.Nickname, run, player.Nickname) : (run, player.Nickname, other, otherPlayer.Nickname);
            return PokelolEngine.TradeProblem(from, fromWho, t.FromUid, t.FromGold, to, toWho, t.ToUid, t.ToGold);
        }
    }
}
