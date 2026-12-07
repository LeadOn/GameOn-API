// Regenerates GameOn.Application/LeagueOfLegends/Pokelol/Services/PokelolBuildSnapshot.json: every champion's builds as
// the API would draw them from OP.GG (each position it is really played at, several six-item paths and keystones per
// position), shipped with the API so a PokeLoL champion always has a build to draw from, even when OP.GG is down.
// The pools are built by the API's own code (PokelolBuildPool) against the current Data Dragon items.
//
// Run from the repository root (.NET 10 file-based app):
//   dotnet run scripts/generate_pokelol_build_snapshot.cs
//   dotnet run scripts/generate_pokelol_build_snapshot.cs -- <output path>
// OPGG_REGION picks the region, EUW by default, as in the API.
#:project ../GameOn.Application/GameOn.Application.csproj
#:property PublishAot=false
#:property JsonSerializerIsReflectionEnabledByDefault=true

using System.Text.Json;
using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
using GameOn.External.DataDragon.Implementations;
using GameOn.External.OpGg.Implementations;
using GameOn.External.OpGg.Models;

var output = args.Length > 0
    ? args[0]
    : Path.Combine("GameOn.Application", "LeagueOfLegends", "Pokelol", "Services", "PokelolBuildSnapshot.json");

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
var opgg = new OpggBuildService(http);
var catalog = await new DataDragonService(http).GetCatalog(CancellationToken.None);
if (catalog.Items.Count == 0)
{
    Console.WriteLine("Data Dragon gave no items: the pools would keep components. Aborting.");
    return 1;
}

var keys = (await opgg.GetMainPositions(CancellationToken.None)).Keys
    .OrderBy(k => int.TryParse(k, out var n) ? n : int.MaxValue)
    .ToList();
Console.WriteLine($"Patch {catalog.Version}, {keys.Count} champions listed by OP.GG.");

var champions = new SortedDictionary<string, List<PokelolPositionPool>>(Comparer<string>.Create((a, b) => int.Parse(a).CompareTo(int.Parse(b))));
var failed = new List<string>();
foreach (var key in keys)
{
    IReadOnlyList<OpggPositionBuilds>? builds = null;
    for (var attempt = 1; attempt <= 3 && builds is null; attempt++)
    {
        try
        {
            builds = await opgg.GetChampionBuilds(key, CancellationToken.None);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  {key}: attempt {attempt} failed ({ex.Message.Split('\n')[0]})");
            await Task.Delay(TimeSpan.FromSeconds(2 * attempt));
        }
    }

    var pool = PokelolBuildPool.Build(builds ?? Array.Empty<OpggPositionBuilds>(), catalog);
    if (pool.Count == 0)
    {
        failed.Add(key);
        continue;
    }

    champions[key] = pool;
    Console.WriteLine($"{key}: {string.Join(", ", pool.Select(p => $"{p.Role} {p.Share:P0} ({p.ItemSets.Count} paths, {p.Pages.Count} pages)"))}");

    // Gentle with OP.GG: five pages per champion already.
    await Task.Delay(150);
}

var json = JsonSerializer.Serialize(
    new { version = catalog.Version, at = DateTime.UtcNow.ToString("yyyy-MM-dd"), champions },
    new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
await File.WriteAllTextAsync(output, json);

Console.WriteLine($"{champions.Count} champions written to {output}.");
if (failed.Count > 0)
{
    Console.WriteLine($"No build for: {string.Join(", ", failed)}");
}

return 0;
