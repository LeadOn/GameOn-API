// <copyright file="PokelolRunViews.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Services
{
    using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;
    using GameOn.Domain;

    /// <summary>
    /// What the front reads of a run: the document, plus what the rules derive from it.
    /// </summary>
    public static class PokelolRunViews
    {
        // Enough to meet some on the road, without turning it into a graveyard.
        private const int GravesShown = 3;

        /// <summary>
        /// The run's report: survival is the score runs are compared on.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="now">Current time.</param>
        /// <returns>The report.</returns>
        public static PokelolRunSummaryDto Summary(PokelolRunState run, DateTime now)
        {
            var counted = run.Games.Where(g => g.Valid).ToList();
            var wins = counted.Count(g => g.Win);
            var normal = run.Mode == "normal";
            var abs = counted.Where(g => g.AbsAfter is not null).Select(g => g.AbsAfter!.Value).ToList();
            int? avgAbs = abs.Count > 0 ? (int)Math.Round(abs.Average()) : null;
            var peak = run.PeakAbs;
            int How(string how) => run.Champions.Count(c => c.ObtainedHow == how);
            var survived = run.ValidGames > 0 ? run.ValidGames : counted.Count;
            var queueFactor = PokelolRuleBook.QueueFactor(run.Mode);
            var eloFactor = normal ? 1 : PokelolRuleBook.EloFactor(avgAbs, counted.Select(g => g.RankAfter?.Tier));

            return new PokelolRunSummaryDto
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
                AvgElo = normal ? "Normale" : avgAbs is not null ? PokelolRanks.ShortLabel(PokelolRanks.FromAbs(avgAbs.Value)) : "—",
                PeakElo = peak is null ? "—" : normal ? $"{peak} pts" : PokelolRanks.ShortLabel(PokelolRanks.FromAbs(peak.Value)),
                Alive = run.Champions.Count(c => c.Status is "alive" or "stolen" or "daycare"),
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
        public static PokelolPlayerRefDto PlayerRef(Player player) => new PokelolPlayerRefDto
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
        public static PokelolRunCardDto Card(PokelolRunState run, Player player, DateTime now)
        {
            var live = run.Status is "active" or "paused" or "starter";

            // A finished run has no team left worth showing: its most played champions tell its story instead.
            var team = live
                ? PokelolEngine.TeamChamps(run)
                : run.Champions.OrderByDescending(c => c.Stats.Games).ThenBy(c => c.ObtainedOn).Take(6).ToList();

            return new PokelolRunCardDto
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
                Weather = PokelolEngine.Weather(run),
                Summary = Summary(run, now),
                Team = team,
                Starter = run.Champions.FirstOrDefault(c => c.ObtainedHow == "starter"),
                Outdated = PokelolEngine.IsOutdated(run),
                Won = run.Won,
            };
        }

        /// <summary>
        /// The latest graves of a run, for the road of the other players.
        /// </summary>
        /// <param name="run">Run document.</param>
        /// <returns>The graves, the latest first.</returns>
        public static List<PokelolGraveDto> Graves(PokelolRunState run) => run.Champions
            .Where(c => c.Status is "dead" or "gone" && c.Epitaph is not null)
            .OrderByDescending(c => c.DiedOn)
            .Take(GravesShown)
            .Select(c => new PokelolGraveDto
            {
                Uid = c.Uid,
                ChampionId = c.ChampionId,
                Name = string.IsNullOrEmpty(c.Nickname) ? c.Name : c.Nickname,
                Level = c.Level,
                Epitaph = c.Epitaph!,
                Rank = run.Games.LastOrDefault(g => g.No <= c.DeathGame && g.RankAfter is not null)?.RankAfter ?? run.Rank,
                Flowers = c.Flowers,
            })
            .ToList();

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
        public static PokelolRunDto Dto(PokelolRun entity, PokelolRunState run, Player player, int? viewerId, DateTime now, PokelolContext? ctx = null)
        {
            var status = new Dictionary<string, PokelolChampionStatusDto>();
            foreach (var c in run.Champions.Where(c => c.Status == "alive"))
            {
                status[c.Uid] = new PokelolChampionStatusDto
                {
                    Resting = PokelolRuleBook.IsResting(c),
                    RestWaived = PokelolRuleBook.IsOut(c) && run.Team.Contains(c.Uid) && !PokelolRuleBook.HasOtherPlayable(run, c, ctx?.OwnedChampions),
                    Risks = PokelolRuleBook.LeaveRisks(run, c),
                    ExtraItemSlots = PokelolRuleBook.ExtraSlotsAt(c.Level),
                    EggWait = PokelolRuleBook.EggWait(run, c),
                    EggParent = PokelolRuleBook.CanParentEgg(run, c),
                    Evolution = ctx is null ? null : PokelolEngine.EvolutionOffer(run, c, ctx),
                    Skins = ctx is null ? null : PokelolEngine.FreeSkins(run, c, ctx.Catalog),
                    Region = PokelolEngine.RegionEffect(run, c),
                };
            }

            var owner = viewerId is not null && viewerId == entity.PlayerId;
            return new PokelolRunDto
            {
                Run = run,
                Player = PlayerRef(player),
                CanEdit = owner,
                Outdated = PokelolEngine.IsOutdated(run),
                CanUndo = owner && entity.UndoState is not null && run.Status is "active" or "paused" or "over",
                TeamSize = PokelolEngine.TeamSize(run),
                CanEditTeam = PokelolEngine.CanEditTeam(run),
                Summary = Summary(run, now),
                ChampionStatus = status,
                OwnedSkins = ctx is null ? new Dictionary<string, List<PokelolSkinDto>>() : OwnedSkins(run, ctx),
                OwnedChampions = ctx?.OwnedChampions?.OrderBy(k => int.TryParse(k, out var n) ? n : int.MaxValue).ToList(),
                Upcoming = PokelolEngine.UpcomingEvents(run, PokelolEngine.UpcomingCount),
                TradeWait = PokelolEngine.TradeWait(run),
                LevelPerks = PokelolRuleBook.LevelPerksOf(run.Version),
                PcAccess = PokelolEngine.PcAccess(run),
                CenterIn = PokelolEngine.CenterIn(run),
                DaycareIn = PokelolEngine.DaycareIn(run),
                CrossroadsIn = PokelolEngine.CrossroadsIn(run),
                MerchantIn = PokelolEngine.MerchantIn(run),
                Nemesis = PokelolEngine.Nemesis(run),
                Weather = PokelolEngine.Weather(run),
                SyncMessage = entity.SyncMessage,
                LastSyncOn = entity.LastSyncOn,
            };
        }

        /// <summary>
        /// The skins the owner owns, named, for the champions that may need them: the candidates of a wheel not
        /// yet settled (its strip shows them) and the champions who can evolve (they pick one). Nobody from rules version 5:
        /// a wheel gives the base skin, and an evolution lists its own (PokelolEngine.EvolutionOffer).
        /// </summary>
        /// <param name="run">Run document.</param>
        /// <param name="ctx">Engine context of the owner.</param>
        /// <returns>Skins by champion key, base skin excluded.</returns>
        public static Dictionary<string, List<PokelolSkinDto>> OwnedSkins(PokelolRunState run, PokelolContext ctx)
        {
            var result = new Dictionary<string, List<PokelolSkinDto>>();
            if (ctx.OwnedSkins is null || run.Version >= PokelolEngine.RulesV5)
            {
                return result;
            }

            var keys = run.Wheels
                .Where(w => w.Status is "ready" or "spun")
                .SelectMany(w => w.Candidates.Select(x => x.Key))
                .Concat(run.Champions.Where(c => c.Status == "alive" && c.Level >= PokelolEngine.EvolutionLevel(run, 2) && c.PreEvolution is null).Select(c => c.Key))
                .Distinct();
            foreach (var key in keys)
            {
                var meta = ctx.Catalog.ChampionByKey(key);
                if (meta is null || !ctx.OwnedSkins.TryGetValue(key, out var nums))
                {
                    continue;
                }

                var skins = meta.RealSkins.Where(s => nums.Contains(s.Num)).Select(s => new PokelolSkinDto { Num = s.Num, Name = s.Name }).ToList();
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
        public static void WriteColumns(PokelolRun entity, PokelolRunState run, DateTime now)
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
            entity.State = PokelolJson.Write(run);
        }
    }
}
