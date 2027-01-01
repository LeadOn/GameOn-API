// <copyright file="PokelolEngine.Regions.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

namespace GameOn.Application.LeagueOfLegends.Pokelol.Engine
{
    using GameOn.Common.DTOs.LeagueOfLegends.Pokelol;

    /// <content>
    /// What the weather does to the champion played because of its region (rules version 6): each region likes one weather and
    /// fears another.
    /// </content>
    public static partial class PokelolEngine
    {
        private const int LikedHeal = 5;
        private const int LikedGold = 15;
        private const int SunDodgeChance = 15;
        private const int ShadowDodgeChance = 20;
        private const int FeastMax = 5;
        private const int NumbFreezeChance = 15;

        // What each region likes, and under which weathers.
        private static readonly IReadOnlyDictionary<string, (string[] Weathers, string Id, string Name, string Text)> Likes = new Dictionary<string, (string[], string, string, string)>
        {
            ["freljord"] = (new[] { "snow", "blizzard" }, "coldproof", "Enfant du froid", "Ni gel, ni PV perdus dans le blizzard."),
            ["mount-targon"] = (new[] { "snow" }, "heal", "Air des cimes", $"+{LikedHeal} PV après la game."),
            ["shurima"] = (new[] { "sun" }, "learn", "Sous son soleil", "Une victoire remplit une demi-barre d’expérience de plus."),
            ["demacia"] = (new[] { "sun" }, "dodge", "Armure éclatante", $"Chaque mort a {SunDodgeChance} % de chance d’être esquivée."),
            ["ionia"] = (new[] { "sun" }, "tireless", "Jardin paisible", "La game ne le fatigue pas."),
            ["ixtal"] = (new[] { "rain" }, "healWin", "Forêt nourrie", $"+{LikedHeal} PV après une victoire."),
            ["bilgewater"] = (new[] { "rain" }, "gold", "Gros temps, grosse prise", $"+{LikedGold} or par victoire."),
            ["bandle-city"] = (new[] { "rain" }, "friends", "Sous le même parapluie", "Ses coéquipiers ne perdent pas d’affinité."),
            ["shadow-isles"] = (new[] { "fog" }, "shadow", "Chez lui dans la brume", $"Chaque mort a {ShadowDodgeChance} % de chance d’être esquivée."),
            ["zaun"] = (new[] { "fog" }, "statusproof", "Habitué aux vapeurs", "Aucun statut ne l’atteint."),
            ["void"] = (new[] { "fog" }, "feast", "Festin", $"+1 PV par kill, {FeastMax} au maximum."),
            ["piltover"] = (new[] { "storm" }, "insulated", "Paratonnerre", "Aucun coup critique."),
            ["noxus"] = (new[] { "storm" }, "hunt", "Chasse dans l’orage", "Ses chances de capture par kill sont doublées."),
        };

        // What each weather does to those who fear it: one effect per weather, whatever the region.
        private static readonly IReadOnlyDictionary<string, (string[] Regions, string Id, string Name, string Text)> Fears = new Dictionary<string, (string[], string, string, string)>
        {
            ["sun"] = (new[] { "freljord", "shadow-isles", "void" }, "heatstroke", "Coup de chaud", "La game le fatigue deux fois plus."),
            ["rain"] = (new[] { "shurima", "piltover" }, "soaked", "Trempé", "Une victoire ne remplit que la moitié de sa barre d’expérience."),
            ["fog"] = (new[] { "demacia", "mount-targon" }, "lost", "Perdu", "Aucune esquive, et ses kills ne capturent personne."),
            ["storm"] = (new[] { "ionia", "bilgewater", "bandle-city" }, "struck", "Foudroyé", "Sa première mort est un coup critique."),
            ["snow"] = (new[] { "ixtal", "zaun", "noxus" }, "numb", "Engourdi", $"Chaque mort a {NumbFreezeChance} % de chance de le geler."),
        };

        /// <summary>
        /// What each weather does to the champions of every region.
        /// </summary>
        /// <returns>The effects, by region slug, then by weather.</returns>
        public static Dictionary<string, Dictionary<string, PokelolRegionEffect>> RegionWeathers()
            => Likes.Keys.ToDictionary(
                region => region,
                region => PokelolRuleBook.Weathers.Keys
                    .Select(weather => (Weather: weather, Effect: RegionEffect(region, weather)))
                    .Where(x => x.Effect is not null)
                    .ToDictionary(x => x.Weather, x => x.Effect!));

        /// <summary>
        /// What the weather over the next game does to a champion because of its region.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="c">Champion.</param>
        /// <param name="launchedOn">When the game started; null for the next one.</param>
        /// <returns>The effect; null for nothing.</returns>
        public static PokelolRegionEffect? RegionEffect(PokelolRunState run, PokelolChampion? c, DateTime? launchedOn = null)
            => run.Version >= RulesV6 && c?.Region is { } region && SkyOf(run, launchedOn ?? DateTime.MaxValue) is { } sky ? RegionEffect(region, sky.Kind) : null;

        /// <summary>
        /// Writes on each champion the region it comes from, once it is known: the weather goes by it, even when Riot's
        /// Universe site no longer answers.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="traits">Champion positions and regions, null when they could not be read.</param>
        public static void LearnRegions(PokelolRunState run, PokelolTraits? traits)
        {
            foreach (var c in run.Champions.Where(c => c.Region is null))
            {
                c.Region = traits?.RegionOf(c.Key);
            }
        }

        // The affinity a game gives to the champion played: what tires it.
        private static int Tires(PokelolRegionEffect? sky) => sky?.Id switch { "tireless" => 0, "heatstroke" => 2, _ => 1 };

        // The halves of a level a win gives more, or less, than usual.
        private static int HalvesMore(PokelolGameRecord rec)
        {
            var sky = rec.Region?.Id switch { "learn" => 1, "soaked" => -1, _ => 0 };
            return rec.Path == "dojo" ? sky + 1 : sky;
        }

        private static PokelolRegionEffect? RegionEffect(string region, string weather)
        {
            if (Likes.TryGetValue(region, out var like) && like.Weathers.Contains(weather))
            {
                return new PokelolRegionEffect { Id = like.Id, Liked = true, Name = like.Name, Text = like.Text };
            }

            return Fears.TryGetValue(weather, out var fear) && fear.Regions.Contains(region)
                ? new PokelolRegionEffect { Id = fear.Id, Name = fear.Name, Text = fear.Text }
                : null;
        }
    }
}
