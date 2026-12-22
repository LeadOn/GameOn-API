// <copyright file="NuzlolRunViews.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Nuzlol.Services
{
    using GameOn.Application.LeagueOfLegends.Nuzlol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Nuzlol;
    using GameOn.Domain;

    /// <summary>
    /// What the front reads of a run: the document, plus what the rules derive from it.
    /// </summary>
    public static class NuzlolRunViews
    {
        /// <summary>
        /// The run's report: survival is the score runs are compared on.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The report.</returns>
        public static NuzlolRunSummaryDto Summary(NuzlolRunState run, DateTime now)
        {
            var counted = run.Games.Where(g => g.Valid).ToList();
            var wins = counted.Count(g => g.Win);
            var normal = run.Mode == "normal";
            var abs = counted.Where(g => g.AbsAfter is not null).Select(g => g.AbsAfter!.Value).ToList();
            int? avgAbs = abs.Count > 0 ? (int)Math.Round(abs.Average()) : null;
            var peak = run.PeakAbs;
            int How(string how) => run.Champions.Count(c => c.ObtainedHow == how);
            var survived = run.ValidGames > 0 ? run.ValidGames : counted.Count;
            var queueFactor = NuzlolRuleBook.QueueFactor(run.Mode);
            var eloFactor = normal ? 1 : NuzlolRuleBook.EloFactor(avgAbs, counted.Select(g => g.RankAfter?.Tier));

            return new NuzlolRunSummaryDto
            {
                Survived = survived,
                Score = Math.Round(survived * queueFactor * eloFactor, 2),
                QueueFactor = queueFactor,
                EloFactor = eloFactor,
                Wins = wins,
                Losses = counted.Count - wins,
                Days = run.StartedOn is null ? 0 : (int)Math.Floor(((run.EndedOn ?? now) - run.StartedOn.Value).TotalDays) + 1,

                // Normal games: nobody else's MMR is readable, so there is no average elo to give.
                AvgAbs = normal ? null : avgAbs,
                AvgElo = normal ? "Normale" : avgAbs is not null ? NuzlolRanks.ShortLabel(NuzlolRanks.FromAbs(avgAbs.Value)) : "—",
                PeakElo = peak is null ? "—" : normal ? $"{peak} pts" : NuzlolRanks.ShortLabel(NuzlolRanks.FromAbs(peak.Value)),
                Alive = run.Champions.Count(c => c.Status is "alive" or "stolen"),
                Fallen = run.Champions.Count(c => c.Status is "dead" or "gone"),
                Champions = run.Champions.Count,
                Captures = How("wheel"),
                Drops = How("kill"),
                Eggs = How("egg"),
                Shinies = run.Champions.Count(c => c.Shiny),
                BestStreak = run.BestStreak,
                MaxLevel = run.Champions.Count > 0 ? run.Champions.Max(c => c.Level) : 1,
            };
        }

        /// <summary>
        /// The player behind a run.
        /// </summary>
        /// <param name="player">Player.</param>
        /// <returns>The reference.</returns>
        public static NuzlolPlayerRefDto PlayerRef(Player player) => new NuzlolPlayerRefDto
        {
            Id = player.Id,
            Nickname = player.Nickname,
            RiotId = string.IsNullOrEmpty(player.RiotGamesNickname) ? null : $"{player.RiotGamesNickname}#{player.RiotGamesTagLine}",
            ProfilePictureUrl = player.ProfilePictureUrl,
            LolIconId = player.LolIconId,
        };

        /// <summary>
        /// A run in a list.
        /// </summary>
        /// <param name="run">Run document.</param>
        /// <param name="player">Player.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The card.</returns>
        public static NuzlolRunCardDto Card(NuzlolRunState run, Player player, DateTime now)
        {
            var live = run.Status is "active" or "paused" or "starter";

            // A finished run has no team left worth showing: its most played champions tell its story instead.
            var team = live
                ? NuzlolEngine.TeamChamps(run)
                : run.Champions.OrderByDescending(c => c.Stats.Games).ThenBy(c => c.ObtainedOn).Take(6).ToList();

            return new NuzlolRunCardDto
            {
                Id = run.Id,
                Player = PlayerRef(player),
                Number = run.Number,
                Mode = run.Mode,
                Status = run.Status,
                CreatedOn = run.CreatedOn,
                StartedOn = run.StartedOn,
                EndedOn = run.EndedOn,
                Rank = run.Rank,
                Summary = Summary(run, now),
                Team = team,
                Starter = run.Champions.FirstOrDefault(c => c.ObtainedHow == "starter"),
                Outdated = NuzlolEngine.IsOutdated(run),
                Won = run.Won,
            };
        }

        /// <summary>
        /// A run as the run page reads it.
        /// </summary>
        /// <param name="entity">Stored run.</param>
        /// <param name="run">Run document.</param>
        /// <param name="player">Owner.</param>
        /// <param name="viewerId">The signed-in player, when there is one.</param>
        /// <param name="now">Current time.</param>
        /// <param name="ctx">Engine context of the owner, for the skins they own; null leaves them out.</param>
        /// <returns>The run.</returns>
        public static NuzlolRunDto Dto(NuzlolRun entity, NuzlolRunState run, Player player, int? viewerId, DateTime now, NuzlolContext? ctx = null)
        {
            var status = new Dictionary<string, NuzlolChampionStatusDto>();
            foreach (var c in run.Champions.Where(c => c.Status == "alive"))
            {
                status[c.Uid] = new NuzlolChampionStatusDto
                {
                    Resting = NuzlolRuleBook.IsResting(c),
                    RestWaived = NuzlolRuleBook.IsResting(c) && run.Team.Contains(c.Uid) && !NuzlolRuleBook.HasOtherPlayable(run, c, ctx?.OwnedChampions),
                    Risks = NuzlolRuleBook.LeaveRisks(run, c),
                    ExtraItemSlots = NuzlolRuleBook.ExtraSlotsAt(c.Level),
                    EggWait = NuzlolRuleBook.EggWait(run, c),
                    EggParent = NuzlolRuleBook.CanParentEgg(run, c),
                    Evolution = ctx is null ? null : NuzlolEngine.EvolutionOffer(run, c, ctx),
                };
            }

            var owner = viewerId is not null && viewerId == entity.PlayerId;
            return new NuzlolRunDto
            {
                Run = run,
                Player = PlayerRef(player),
                CanEdit = owner,
                Outdated = NuzlolEngine.IsOutdated(run),
                CanUndo = owner && entity.UndoState is not null && run.Status is "active" or "paused" or "over",
                TeamSize = NuzlolEngine.TeamSize(run),
                CanEditTeam = NuzlolEngine.CanEditTeam(run),
                Summary = Summary(run, now),
                ChampionStatus = status,
                OwnedSkins = ctx is null ? new Dictionary<string, List<NuzlolSkinDto>>() : OwnedSkins(run, ctx),
                OwnedChampions = ctx?.OwnedChampions?.OrderBy(k => int.TryParse(k, out var n) ? n : int.MaxValue).ToList(),
                Upcoming = NuzlolEngine.UpcomingEvents(run, NuzlolEngine.UpcomingCount),
                TradeWait = NuzlolEngine.TradeWait(run),
                LevelPerks = NuzlolRuleBook.LevelPerksOf(run.Version),
                PcAccess = NuzlolEngine.PcAccess(run),
                SyncMessage = entity.SyncMessage,
                LastSyncOn = entity.LastSyncOn,
            };
        }

        /// <summary>
        /// The skins the owner owns, named, for the champions that may need them: the candidates of a wheel not
        /// yet settled (its strip shows them) and the champions who can evolve (they pick one). Nobody from rules version 5:
        /// a wheel gives the base skin, and an evolution lists its own (NuzlolEngine.EvolutionOffer).
        /// </summary>
        /// <param name="run">Run document.</param>
        /// <param name="ctx">Engine context of the owner.</param>
        /// <returns>Skins by champion key, base skin excluded.</returns>
        public static Dictionary<string, List<NuzlolSkinDto>> OwnedSkins(NuzlolRunState run, NuzlolContext ctx)
        {
            var result = new Dictionary<string, List<NuzlolSkinDto>>();
            if (ctx.OwnedSkins is null || run.Version >= NuzlolEngine.RulesV5)
            {
                return result;
            }

            var keys = run.Wheels
                .Where(w => w.Status is "ready" or "spun")
                .SelectMany(w => w.Candidates.Select(x => x.Key))
                .Concat(run.Champions.Where(c => c.Status == "alive" && c.Level >= run.Rules.MaxLevel && c.PreEvolution is null).Select(c => c.Key))
                .Distinct();
            foreach (var key in keys)
            {
                var meta = ctx.Catalog.ChampionByKey(key);
                if (meta is null || !ctx.OwnedSkins.TryGetValue(key, out var nums))
                {
                    continue;
                }

                var skins = meta.RealSkins.Where(s => nums.Contains(s.Num)).Select(s => new NuzlolSkinDto { Num = s.Num, Name = s.Name }).ToList();
                if (skins.Count > 0)
                {
                    result[key] = skins;
                }
            }

            return result;
        }

        /// <summary>
        /// Copies what lists sort and filter on from the document to the run's columns.
        /// </summary>
        /// <param name="entity">Stored run.</param>
        /// <param name="run">Run document.</param>
        /// <param name="now">Current time.</param>
        public static void WriteColumns(NuzlolRun entity, NuzlolRunState run, DateTime now)
        {
            var summary = Summary(run, now);
            run.Id = entity.Id;
            entity.Mode = run.Mode;
            entity.Status = run.Status;
            entity.Survived = summary.Survived;
            entity.AverageAbsoluteLp = summary.AvgAbs;
            entity.StartedOn = run.StartedOn;
            entity.EndedOn = run.EndedOn;
            entity.UpdatedOn = now;
            entity.State = NuzlolJson.Write(run);
        }
    }
}
