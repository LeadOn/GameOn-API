// Regenerates GameOn.Application/LeagueOfLegends/Pokelol/Services/PokelolSkinValues.json: what every skin is worth in RP,
// so PokeLoL can tell the cheap skins from the dear ones (Data Dragon gives no price). The shop price comes from Meraki
// Analytics when it knows it, else what the client's rarity (CommunityDragon) stands for (PokelolSkinValues.OfRarity).
// Optional upkeep: the API values the skins released since by their rarity on its own.
//
// Run from the repository root (.NET 10 file-based app):
//   dotnet run scripts/generate_pokelol_skin_values.cs
#:project ../GameOn.Application/GameOn.Application.csproj
#:property PublishAot=false
#:property JsonSerializerIsReflectionEnabledByDefault=true

using System.Text.Json;
using GameOn.Application.LeagueOfLegends.Pokelol.Engine;
using GameOn.External.CommunityDragon.Implementations;
using GameOn.External.DataDragon.Implementations;

// The dearest skin sold straight from the shop: a higher figure in Meraki's data is not RP.
const int DearestSold = 3250;

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
var catalog = await new DataDragonService(http).GetCatalog(CancellationToken.None);
var rarities = await new CommunityDragonSkinService(http).GetRarities(CancellationToken.None);
using var meraki = JsonDocument.Parse(await http.GetStringAsync("https://cdn.merakianalytics.com/riot/lol/resources/latest/en-US/champions.json"));
var prices = meraki.RootElement.EnumerateObject()
    .SelectMany(c => c.Value.GetProperty("skins").EnumerateArray())
    .Where(s => s.GetProperty("cost").ValueKind == JsonValueKind.Number && s.GetProperty("cost").GetInt32() <= DearestSold)
    .GroupBy(s => s.GetProperty("id").GetInt32())
    .ToDictionary(g => g.Key, g => g.First().GetProperty("cost").GetInt32());

var values = new SortedDictionary<int, int>();
foreach (var champion in catalog.Champions)
{
    foreach (var skin in champion.RealSkins)
    {
        var id = PokelolSkinValues.IdOf(champion.Key, skin.Num);
        if (prices.TryGetValue(id, out var price))
        {
            values[id] = price;
        }
        else if (rarities.TryGetValue(id, out var rarity))
        {
            values[id] = PokelolSkinValues.OfRarity(rarity);
        }
    }
}

var output = Path.Combine("GameOn.Application", "LeagueOfLegends", "Pokelol", "Services", "PokelolSkinValues.json");
await File.WriteAllTextAsync(output, JsonSerializer.Serialize(values));
Console.WriteLine($"Patch {catalog.Version}: {values.Count} skins valued, {values.Keys.Count(prices.ContainsKey)} at their shop price, in {output}.");
return 0;
