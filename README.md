<p align="center">
    <picture>
        <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/LeadOn/GameOn-Front/main/public/assets/img/brand/gameon-logo-dark.svg" />
        <img src="https://raw.githubusercontent.com/LeadOn/GameOn-Front/main/public/assets/img/brand/gameon-logo-light.svg" alt="GameOn!" width="420" />
    </picture>
</p>

<h1 align="center">GameOn! API</h1>

<p align="center">
    <strong>The back-end that tracks a group of friends across real and virtual games.</strong><br />
    FIFA tournaments, League of Legends and Valorant: one API, one database, one sign-in.
</p>

<p align="center">
    <img alt="Version" src="https://img.shields.io/badge/version-9.5.0-2f6f5e" />
    <img alt=".NET" src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" />
    <img alt="SQL Server" src="https://img.shields.io/badge/SQL%20Server-EF%20Core%2010-CC2927?logo=microsoftsqlserver&logoColor=white" />
    <img alt="Keycloak" src="https://img.shields.io/badge/auth-Keycloak%20JWT-4D4D4D?logo=keycloak&logoColor=white" />
    <img alt="Swagger" src="https://img.shields.io/badge/docs-Swagger-85EA2D?logo=swagger&logoColor=black" />
</p>

<p align="center">
    <a href="https://gameon-api.valentinvirot.fr/swagger">API documentation</a> ·
    <a href="https://github.com/LeadOn/Jungle-Diff">JungleDiff</a> ·
    <a href="https://github.com/LeadOn/PeekDiff">PeekDiff</a> ·
    <a href="https://gameon.valentinvirot.fr">GameOn! Front</a>
</p>

GameOn! is an ASP.NET Core API on .NET 10, built with Clean Architecture and CQRS (MediatR). It started
as a FIFA tournament manager and now follows "the crew", a closed group of players, in three games. It
synchronises their accounts with the game publishers, computes what the publishers do not give
(LP per game, ratings, records, MVPs), and serves it to three front ends.

## 🎮 Who uses it

| | Front end | Game | What it reads |
| --- | --- | --- | --- |
| <img src="https://raw.githubusercontent.com/LeadOn/Jungle-Diff/main/app/assets/img/JungleDiff_Logo.png" alt="" width="40" /> | [**JungleDiff**](https://github.com/LeadOn/Jungle-Diff) ([junglediff.fr](https://junglediff.fr)) | League of Legends | `lol/...`, `Player`, plus a desktop app that reads the League client and relays through the site |
| <img src="https://raw.githubusercontent.com/LeadOn/Jungle-Diff/main/app/assets/img/PeekDiff_Logo.png" alt="" width="40" /> | [**PeekDiff**](https://github.com/LeadOn/PeekDiff) ([val.junglediff.fr](https://val.junglediff.fr)) | Valorant | `val/...`, `Player` |
| <picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/LeadOn/GameOn-Front/main/public/assets/img/brand/gameon-shield-dark.svg" /><img src="https://raw.githubusercontent.com/LeadOn/GameOn-Front/main/public/assets/img/brand/gameon-shield-light.svg" alt="" width="40" /></picture> | [**GameOn! Front**](https://github.com/LeadOn/GameOn-Front) ([gameon.valentinvirot.fr](https://gameon.valentinvirot.fr)) | FIFA and the shared content | `fifa/...`, `Common`, `Player`, `Platform`, `Highlight` |

All three share one Keycloak realm: a player signs in once, and their `Player` (created on their first
`GET /Player/me`) is the same in every game. Crew membership, archiving and smurf links live on that
`Player` and apply to every game.

## 🗺️ The games

### ⚽ FIFA

The original purpose of GameOn!: the crew's FIFA matches and tournaments.

- **Games**: create a game, declare its score, list a tournament's games, a player's planned games,
  the latest ones; admins edit and delete.
- **Tournaments**: create, feature, subscribe (with a FIFA team), generate the phase-1 games, score
  them, manage the logo.
- **Seasons, teams, platforms** and **highlights** (a clip linked to a game).
- Routes: `fifa/FifaGame`, `fifa/FifaTeam`, `fifa/Season`, `fifa/Tournament`.

### ⚔️ League of Legends

Read from Riot's own API (account-v1, summoner-v4, league-v4, match-v5, spectator-v5) and enriched with
Data Dragon and CommunityDragon. Served to JungleDiff.

- **The crew** (`lol/Summoner`): accounts in and out of the crew, smurfs linked to a main, a refresh
  from Riot per account or for every rank, the profile with its period, queue and position filters
  (performance KPIs, champions, roles, duos), the rank history and **the LP won or lost on every ranked
  game** (`rank/changes`), which Riot does not give: it is pinned from rank snapshots, or taken from the
  player's own League client when the JungleDiff desktop app read it.
- **What a profile shows beyond the games** (`lol/Summoner/{id}/…`, anonymous): `mastery` (champion-mastery-v4,
  read every six hours with the challenges of challenges-v1 — their points, level, percentile and the title
  worn, named from CommunityDragon — which the player carries), `seasons` (the peak, end, lowest, W/L and main
  champion of every ranked season and split, each value with its source: the League client, JungleDiff's rank
  readings, OP.GG or an admin) and `collection` (the champions and skins the desktop app read).
  `POST lol/Summoner/client-profile` takes what the player's client says of their own account and Riot's API
  does not serve: honor, and the peaks and ends of the splits; `PUT lol/Ranked/seasons` lets an admin correct
  a season (never overwritten by the client or OP.GG), `GET`/`PUT lol/Ranked/seasons/catalog` manages the
  split catalogue and re-links rank snapshots, and `POST lol/Ranked/seasons/import-opgg` (admin) imports
  missing past-season history from OP.GG. `lol/Ranked/apex?queue=` says what Grandmaster and Challenger take
  (places, fewest LP).
- **Games** (`lol/Match`): a player's history and the crew's latest games (paginated, filterable,
  with or without smurfs), a game with its timeline, a resync from Riot, and the imports:
  `{id}/import` (a matchmade game, from match-v5), `custom/import` (admin) and `custom/client` (a
  player's own custom game, sent by the desktop app — custom games are not on Riot's API), plus
  `{id}/client-rank` (the exact LP a client read around a game) and `rank-changes/recompute` (admin).
  Every participant gets derived stats, a rating, and the game an MVP and an ACE.
- **The week and the records**: `lol/Home` (the crew's last seven days, day by day, the fact of the
  week, the player of the week, the records) and `lol/Stats/global` (all-time crew awards, filtered by
  queue, period and smurfs).
- **Live games** (`lol/Live`): who is in game right now, from spectator-v5 behind a one-minute cache.
- **rAImmus, the AI coach** (`lol/Coach`): a written analysis of one player's game, generated on
  demand by an LLM behind a queue (a `GET` answers the report, its place in the queue, or `404` when
  nobody asked yet).
- **PokeLoL** (`lol/pokelol`): a Pokémon-style survival challenge played on the crew's real ranked games — the whole
  rule engine runs here (starters, capture wheel, kill drops, fusion eggs, levels, evolutions, shop,
  memorial), deterministic so that every reader sees the same draws. Builds come from OP.GG, champion
  regions from Riot Universe. The leaderboard ranks each player's best run by score: games survived ×
  the queue (Normal 1, Flex 1.5, Solo/Duo 2) × the average elo (Iron 1, 0.5 more per tier).
  `GET lol/pokelol/games?matchIds=…&playerId=` tells which runs recorded some crew games, with each
  game's record in the run: JungleDiff's PokeLoL badges in a match history and its match page band.
  The fronts only show the rules: the meta gives the item slots each level opens (`levelSlots`), a run
  gives each living champion's slots, egg wait and whether its rest is waived (`championStatus`), `GET lol/pokelol/runs/{id}/eggs/preview?parents=…` what an egg could hatch.
  A refusal answers `{ message, code }`: the French message for the player, a stable code for the
  front (`run_changed`, `queue_taken`, `nothing_to_undo`, `run_not_found`, `not_owner`,
  `unknown_action`, `riot_id_missing`, `wrong_account`, else `refused`, `unauthenticated`,
  `forbidden`, `not_found`, `conflict` or `unavailable` by status). A toast carries `shiny`.
- **Queues** (`lol/Queue`): Riot's queue list, synchronised daily.

### 🎯 Valorant

Read through [HenrikDev](https://api.henrikdev.xyz), which needs no Riot production key for Valorant,
plus valorant-api.com for maps. Served to PeekDiff.

- **Players** (`val/player`): profile, rank and RR history (the true RR change per game), seasons and
  act results, agent mastery, accolades, kill and death heatmaps per map, crew and smurf management.
- **Matches** (`val/match`): history, a match with its rounds, kills, positions and damage, the
  economy per round, a resync from HenrikDev.
- **Advanced stats**: ACS, ADR, KAST, clutches, trades and a GameOn! rating out of 10 that names the
  MVP; **crew records** (`val/stats/global`) and the **home recap** (`val/home`).
- **Premier** (`val/premier`) and an **admin queue** (`val/admin`: backfill, reimport, extras,
  recompute), served by a background consumer that respects HenrikDev's 30 requests per minute.

### 🧩 Shared

- `Player` — profiles (created from the Keycloak token), the profile picture (S3), archiving, Riot IDs.
- `Platform`, `Highlight` (admin writes), `Common` (the GameOn! home and global stats),
  `Admin/dashboard` (admin counters).

## 🏗️ Architecture

```
GameOn.Presentation   controllers, Program.cs (auth, CORS, Swagger)
GameOn.Application    CQRS features per game (Commands / Queries + handlers), pure services, background jobs
GameOn.Domain         entities
GameOn.Persistence    GameOnContext (EF Core 10, SQL Server) and migrations
GameOn.External       Riot Games, Data Dragon, CommunityDragon, OP.GG, Riot Universe, HenrikDev, LLM providers, S3
GameOn.Common         DTOs, interfaces, exceptions
GameOn.Application.Tests  xUnit
```

A request goes from a controller to a MediatR command or query, whose handler validates its input,
works through `IApplicationDbContext` and answers a typed result that the controller maps to an HTTP
status. Logic worth testing on its own (the LP calculator, the custom game import policy, the PokeLoL
engine) lives in pure static services.

- **Auth**: JWT bearer tokens issued by Keycloak (`JWT_AUTHORITY`, `JWT_AUDIENCE`). Admin routes require
  the `gameon_admin` realm role. Most reads are anonymous.
- **Documentation**: Swagger UI at `/swagger`, the OpenAPI document at `/swagger/v1/swagger.json`
  (version 9.0.0). A Postman collection lives in `GameOn.Documentation/`.

### Background jobs

| Job | Every | Does |
| --- | --- | --- |
| `RefreshLeagueSummonerRanksJob` | 20 min | Refreshes every LoL rank (and so the LP snapshots) |
| `RefreshLeagueQueuesJob` | 24 h | Synchronises Riot's queue list |
| `RefreshLeaguePlayerExtrasJob` | 6 h | Reads the champion mastery and challenges of every account not archived |
| `RefreshLoLApexCutoffsJob` | 6 h | Reads what Grandmaster and Challenger take in both ranked queues |
| `ProcessLoLCoachQueueJob` | continuous | The coach queue's single consumer, paced for the LLM provider |
| `SyncPokelolRunsJob` | 3 min | Applies new games to every PokeLoL run in progress |
| `RefreshValorantPlayerRanksJob` | 30 min | Refreshes Valorant profiles, ranks and recent matches |
| `ProcessValorantBackgroundQueueJob` | continuous | Runs Valorant backfills, reimports and extras at low priority |
| `RefreshValorantPlayerExtrasJob` | 24 h | Queues accolades, agent mastery and Premier for every account |

The coach and Valorant queues and the PokeLoL run lock live in memory: the API is meant to run as a
**single instance**. `BACKGROUND_JOBS_DISABLED=true` starts none of the jobs, for an instance run next
to the deployed one on the same database (a developer's).

## ⚙️ Configuration

Everything comes from environment variables (`appsettings` plays no part).

**Required**

| Variable | Purpose |
| --- | --- |
| `DB_CONNECTION_STRING` | SQL Server connection string |
| `JWT_AUTHORITY`, `JWT_AUDIENCE` | Keycloak realm issuer and the token audience |
| `MEDIATR_LICENSE_KEY` | MediatR licence key |
| `RIOT_GAMES_API_KEY` | Riot Games API key |
| `RIOT_GAMES_ACCOUNT_API_ROUTE` | Regional Riot host, e.g. `europe.api.riotgames.com` (account-v1, match-v5) |
| `RIOT_GAMES_SUMMONER_API_ROUTE` | Platform Riot host, e.g. `euw1.api.riotgames.com` (summoner-v4, league-v4, spectator-v5) |
| `S3_ENDPOINT`, `S3_ACCESS_KEY`, `S3_SECRET_KEY`, `S3_BUCKET_NAME` | S3 storage (Garage, through the MinIO .NET client) |
| `S3_REGION` | S3 region; must match Garage's `s3_region` (`garage`). Empty = resolved by the server |
| `S3_PP_BASE_PATH`, `S3_TP_BASE_PATH` | Paths of profile pictures and tournament logos in the bucket |
| `DEFAULT_PROFILE_PIC` | Picture served to a player without one |

**Optional**

| Variable | Default | Purpose |
| --- | --- | --- |
| `CURRENT_SEASON` | `1` | Current FIFA season (creating a FIFA game needs it) |
| `DEFAULT_PLATFORM` | `1` | Platform of generated tournament games |
| `BACKGROUND_JOBS_DISABLED` | off | `true` or `1`: start no background job |
| `POKELOL_OPEN_SINCE` | — (closed) | Opens PokeLoL to the players an admin allowed (`PATCH /Player/{id}/pokelol?allowed=`): the date it opened, ISO 8601, UTC without an offset (`2027-01-10T18:00:00Z`). Without it the `lol/pokelol` routes answer 404 (`closed`) and no run takes a game. Runs never take a game ended before it, so set it to the day of the reopening, then leave it: an earlier date would give them the games played while it was closed |
| `OPGG_REGION` | `EUW` | OP.GG region (PokeLoL builds and historical ranked season import) |
| `HENRIKDEV_API_KEY` | — | HenrikDev key (Valorant) |
| `HENRIKDEV_API_BASE_URL` | `https://api.henrikdev.xyz` | HenrikDev host |
| `LLM_PROVIDER` | `groq` | Coach model provider: `groq`, `gemini` or `ollama` (any other value stops the start) |
| `GEMINI_API_KEY`, `GEMINI_MODEL` | —, `gemini-3.6-flash` | Gemini |
| `GROQ_API_KEY`, `GROQ_MODEL` | —, `openai/gpt-oss-120b` | Groq |
| `OLLAMA_BASE_URL`, `OLLAMA_MODEL`, `OLLAMA_KEEP_ALIVE` | —, `qwen3.5:9b`, `30m` | Ollama (the URL is required with this provider) |
| `LLM_TIMEOUT_SECONDS` | `180` (`900` with Ollama) | Timeout of one generation |
| `LLM_MIN_INTERVAL_SECONDS` | `35` Groq, `12` Gemini | Minimum gap between two generations |
| `LLM_NUM_CTX`, `LLM_NUM_PREDICT`, `LLM_NUM_THREADS` | `8192`, `1024`, `0` | Ollama tuning |

## 🚀 Running it

**Locally**: copy `GameOn.Presentation/Properties/launchSettings-example.json` to
`launchSettings.json`, fill it in, then:

```bash
dotnet run --project GameOn.Presentation --launch-profile Local
```

The API listens on `http://localhost:5184`, Swagger at `/swagger`. The example profile sets
`BACKGROUND_JOBS_DISABLED=true`: keep it whenever the connection string points at a database that a
deployed instance also uses.

**Migrations** are not applied at startup. Apply them with the EF Core tools:

```bash
dotnet ef database update --project GameOn.Persistence --startup-project GameOn.Presentation
```

**Docker**: the `Dockerfile` builds on the .NET 10 SDK and runs on the ASP.NET 10 runtime, listening on
port 80.

```bash
docker build -t gameon-api .
```

**Tests**:

```bash
dotnet test GameOn.Application.Tests
```

They cover the LP calculator, the League client account resolver, the custom game import policy, the game
import (against a simulated Riot and an in-memory SQLite database, never a real key or database) and the
PokeLoL engine. There is no CI pipeline: build and test before deploying.

## 🖥️ The JungleDiff desktop app

Since 8.0.0 the API accepts what a player's own League client knows, read by the
[JungleDiff desktop app](https://github.com/LeadOn/Jungle-Diff/tree/main/desktop) and relayed by the site
with the player's session: owned skins for any of the player's accounts (`POST lol/pokelol/me/skins`),
the game in progress (`POST lol/pokelol/me/live`), the exact LP around a ranked game
(`POST lol/Match/{id}/client-rank`) and custom games (`POST lol/Match/custom/client`). What the client
says is the player's word, so the API checks it: the account must be one of the player's (matched by
Riot ID, since the client's PUUID is not the one Riot's web API gives), a reading must agree with
match-v5's result and stay within what one game can move, and a custom game must be one the player
played, in a custom lobby, without ever overwriting a matchmade game or a stored timeline.

## 📜 Versions

| Version | What changed |
| --- | --- |
| **9.5.0** (2027-01-02) | PokeLoL, for rules version 6, **runs already started included** (rules revision 11); no migration of its own. The PC opens every 7 to 12 games (10 to 25 before) and is trapped 10 % of the times (5 % before). From level 15 a champion earns an item every five levels (every ten from 20 before), the Full Restore and the candy among them; levels already passed give nothing more. A game Riot refuses to give is no longer asked for again and again, and a game is stored only once read whole. For every run, `pcIn` tells after how many games the PC opens, and **replaces the range of `pcAccess`**: deploy the site 3.5.0 right after, an older one no longer shows when the PC opens. |
| **9.4.0** (2027-01-01) | PokeLoL, the journey, for rules version 6, **runs already started included**; no migration of its own. Crossroads every 6 to 9 games: two paths of five for three games (action `path`, null to stay on the road), with the challenges of three monsters on the way to the Pokémon Center. Eight items to hold (action `hold`), one per champion and one of each per run; a travelling merchant every 15 to 20 games (action `merchant`), one article sold. Each region likes a weather and fears another (`regionWeathers` in the meta). The Nemesis, the enemy champion that killed the player the most, and its revenge (100 gold). For every run: an epitaph per grave, written once from what was recorded, flowers (`POST lol/pokelol/runs/{id}/flowers/{uid}`), the latest graves on the leaderboard's runs, and a Pokédex (`GET lol/pokelol/player/{playerId}/pokedex`). How often a crossroads and the merchant come, and the price of what a champion holds, are rules (`crossroadsMin`…, `prices`). A choice made while a game is going on (path, item given) only works from the next one. |
| **9.3.0** (2027-01-01) | PokeLoL, rules version 6, **runs already started included** (rules revision 10). A defeat is worth something: half a level to the champion played (`halfLevel`, the second one raises it) and 25 gold; the best of the losers (ACE) gets a whole level and 25 gold more (`aceGold`). In a defeat with a teammate AFK (Riot's `hadAfkTeammate`) a death costs 2 health points, as in a win. A game played with a champion off the team counts when nobody of the team could be picked (banned, taken, not owned, resting or frozen; never by a ban of the player's own, which only the desktop app tells from their side's): everything but a level, no health lost (`offTeam`). A Potion costs 100 and gives 30 health points back; new shop item, the full restore (`fullRestore`, 250): 40 health points and any status cured. `me/live` takes the bans of the champion select (`unavailable`, `teamBans`, `ownBan`). Migration `Added_LoLGameTeam_Bans` (one nullable column): **apply it before deploying the API**, then the site (3.3.0). |
| **9.2.0** (2026-12-30) | PokeLoL, rules version 6, **runs already started included** (rules revision 8). A Potion costs 150. New shop item, the Super Bonbon (`candy`, 150): one level for a living champion of the team or the PC, with the gifts and perks of that level. A weather keeps away the status it fights: no frost in the sun, no burn in the rain or the snow. Team Rocket keeps the champions it steals for 1 to 3 games, then the next game is the rescue (`rocket.rescue`): won, they come back; lost, 1 to 3 games again. For every run, whatever its rules: `stats.mvps`, the games each champion was the MVP of, counted from the run's games the first time it is read. The leaderboard's `currentRun` becomes `currentRuns`: every run a player has in progress, one per queue. No migration. |
| **9.1.0** (2026-12-30) | PokeLoL, balance of rules version 6, **runs already started included** (rules revision 7, applied once when a run is read; runs of earlier rules are untouched). Each evolution adds 25 health points (`evolutionHp`: 75, then 100 at most), given to the champions already evolved too; a shiny evolves for them and keeps the skin it wears. The game's MVP earns 50 gold instead of 10. The best player of the losing team (`ace`) loses twice its deaths instead of three times (`aceHpFactor`), a surrender still five. A burn works and counts down on a champion that does not play, the PC included. The weather no longer gets stuck when games are chained: it covers the next game whatever it is worth, and the sun, the rain or the fog come back every 3 to 5 games at the latest. Levels go up to 100, every tenth one from 20 giving an item, the revive last. A revive costs 750; the extra team place (`slot`) is no longer sold, those bought stay, and `max` left the shop items. New action `order-items` (the items of a build in the player's order). An admin's edit accepts a team filling the places it bought. No migration. |
| **9.0.0** (2026-12-29) | **PokeLoL, rules version 6** (new runs only; older ones keep their rules and show as outdated). Champions have 50 health points: a death costs 2, 4 on a critical hit, nothing when dodged, three times as much in a defeat and five in a surrender; a defeat no longer kills by itself; at 0 they are dead. Dying to some champions may poison (never kills, one health point is left), burn or freeze. Potions and cures in the shop, potions in the chests, a Pokémon Center every 12 to 18 games heals the team, statuses included; a daycare every 15 to 25 games takes two champions for 3 to 5 games and gives them back with an egg (action `daycare`), while the shop's eggs cost twice as many wins or so; the revive is the only way back, at half health. The PC may be trapped when it opens (5 %) and swap the team at random; it opens every 10 to 25 games, for a team change to use before the next game. A weather drawn between two games lasts 1 to 3 of them (sun, rain, snow, storm, blizzard, fog: the fog asks for an autofill, and a game the desktop app is sure was not one pays nothing). The leaderboard lists the runs of earlier rules last, without a place. An egg hatches after one game with each parent, won or lost: a lost one leaves that parent's position and region out of what may hatch. Shop items carry a `category`. Gold comes from wins alone (two for a potion, ten for a revive) and every price follows. The second build comes at level 5 and lets the extra items be chosen again; a game is judged on one build, never two mixed. A champion at its affinity limit rests 3 games instead of 2. A shiny (1 in 250) follows the rules but drops twice as often on its kills and wears any skin of its champion. New in the run: `hp`, `ailment`, `extraItemsOpen`, `wounds`, `center`, `pcTrap`, `centerIn`, `daycare`, `daycareIn`, `weather`, `surrender`; `autofill` on `POST lol/pokelol/me/live`; `POST lol/pokelol/admin/runs/{id}/upgrade` (admin) to migrate an individual run to a newer rules version (adapting rules, rescaling gold, initializing HP, anchoring pace counters, converting incubating eggs and ranking it under the new rules). **League of Legends, season-aware rank resets & OP.GG history**: rank history snapshots now carry `seasonId` (`LoLSeasonResolver`), current ranks (`LeagueOfLegendsSoloRank`/Flex, PokeLoL) filter to the active `rankedSeason` (returning `null` before placement), and all LP deltas (Home, 7-day ladder, `EmotionalElevator`, `FillGaps`, PokeLoL) stop at season reset boundaries; client rank reports allow up to 500 LP on wins for Ranked Rush skips. New routes: `GET`/`PUT lol/Ranked/seasons/catalog` (season catalogue admin + snapshot re-linking) and `POST lol/Ranked/seasons/import-opgg` (admin import of missing historical seasons, W/L, and main champion from OP.GG MCP without overwriting admin or client data). `GET lol/Summoner/{id}/rank` supports `seasonId` and `rankedSeason` filters. Migrations: `Added_LoLRankHistory_SeasonId`, `Added_LoLGameParticipantSurrender`, `Added_LoLRankedSeason_OpggExtras`. |
| **8.17.0** (2026-12-27) | League of Legends. **Role-aware match rating v2** (`LoLGameParticipantStatCalculator`): replaces the flat five-term formula with five orthogonal pillars (`combatScore`, `impactScore`, `laneScore`, `economyScore`, `macroScore`, stored as nullable `0–10` columns on `LeagueOfLegendsGameParticipantStat`) weighted per role (`TOP`, `JUNGLE`, `MIDDLE`, `BOTTOM`, `UTILITY`) plus an ARAM/roleless profile, multi-channel impact (offense, frontline/engage, enchanter/peel), 14-minute direct lane matchup diff, smooth logistic curves with soft ceiling above `9.2`, and deterministic MVP/ACE tie-breaking. Degrades cleanly on custom games without challenges or timeline. New admin route `POST lol/Match/stats/recompute` (`since`, `playerId`, `matchId`) to recompute stored match stats, ratings, and MVP/ACE offline without calling Riot. Migration: `Added_LoL_Rating_Pillar_Scores`. |
| **8.16.0** (2026-12-22) | PokeLoL. **Breaking**: one name everywhere, PokeLoL — the routes are `lol/pokelol` (the former ones are gone: JungleDiff and its desktop app must follow), and so are the classes, the tables and the migrations that made them. A database that already has those tables must be renamed by the one-off script, API stopped, before anything else: never run `dotnet ef database update` on it first. **Access**: once open, PokeLoL answers only the players an admin allowed one by one (`PATCH /Player/{id}/pokelol?allowed=`, `pokelolAccess` on a player); nobody is at first, and everyone else, visitors included, gets a 404 (`no_access`). Migration: `Added_PlayerPokelolAccess`, after the script. Fixed: a ranked game waiting for its LP keeps being asked to Riot once its run is over or aside, and never takes the rank read after the next ranked game; a Challenger settled late wins the run whatever came after it; Team Rocket always leaves a champion the player owns in League; a trade received by a version 5 run brings no second life. |
| **8.15.0** (2026-12-22) | PokeLoL. A ranked game counts as soon as it is imported (win, levels, MVP, gold, drops, capture) instead of waiting up to 20 minutes for its LP: it is marked `lpPending` and its LP, rank, rounds, badges and Challenger follow once Riot gives them, game after game in their order; the background sync keeps a run that ended for an hour to settle its last game. Version 5 of the rules, for new runs only (the others show as outdated and keep theirs): champions arrive in their base skin and evolve at levels 5 and 10 into another skin of their player's, without a second life, then wear the base skin or one earned that way (`skin`); a shiny wears its champion's dearest skin; objectives between two captures (soul, 8 kills, finishing with a given item…) pay a chest holding an item (`loot-open`); the PC opens every 8 to 14 games at random; Team Rocket may steal one or two champions for a while. New in the run: `levelPerks`, `pcAccess`, `championStatus[uid].evolution`, `loot`, `rocket`; in the meta: `lootItems`. No migration. |
| **8.14.0** (2026-12-22) | PokeLoL is **closed by default**: `POKELOL_OPEN_SINCE` opens it from a date. Closed, every `lol/pokelol` route but `me/skins` answers 404 (`closed`) and the sync job applies nothing; opened again, runs leave out the games played meanwhile. |
| **8.13.1** (2026-12-14) | Version bump on master after 8.13.0 was merged; no change of behaviour. |
| **8.13.0** (2026-12-14) | PokeLoL. From rules version 2 the level 3 addition (`extra-keystone`) takes a whole second rune page (`page`), kept as the champion's `extraPage` beside `extraKeystone` and judged whole like the build's pages; a version 1 run still allows a keystone alone, and a second keystone chosen alone before stays as it is. A second page that plays the same as a page already imposed is refused, and an admin edit that changes the second keystone without its page has that page checked again. A game played support (Riot's `UTILITY`) keeps its support item whatever the build: it is neither judged nor recorded into a build still filling up. A support item is a known one or a lane item earning gold (`GoldPer` and `Lane`): Stormsurge, tagged `GoldPer` only, no longer reads as one, on existing runs too: a champion imposed Support AP or Support AD whose build holds Stormsurge and no real support item is read as AP or Lethality from its next read (the idempotent repair `RepairSupportArchetypes`). No migration. |
| **8.12.0** (2026-12-13) | What a League profile shows beyond the games, all additive. `GET lol/Summoner/{id}/mastery` (champion-mastery-v4), `seasons` (ranks by ranked season and split: peak, end, lowest, each with its source) and `collection` (champions and skins read by the desktop app); the player gets `lolChallengePoints`, `lolChallengeLevel`, `lolChallengePercentile`, `lolTitleId`, `lolTitle` (challenges-v1, the title named from CommunityDragon), `lolHonorLevel`, `lolHonorCheckpoint` and their reading dates. `POST lol/Summoner/client-profile` records honor and the splits' peaks and ends from the player's League client (own accounts only, a 400 for an unreadable report); `PUT lol/Ranked/seasons` (admin) corrects a season; `GET lol/Ranked/apex?queue=` gives what Grandmaster and Challenger take. Jobs `RefreshLeaguePlayerExtrasJob` and `RefreshLoLApexCutoffsJob` (6 h). Migration `Added_LoL_Client_Profile_Data` (tables `LoLChampionMastery`, `LoLSeason` seeded with Riot's seasons 1 to 24, `LoLRankedSeason`, `LoLApexCutoff`, nine player columns). |
| **8.11.0** (2026-12-13) | PokeLoL rules version 4 (minor). Summoner spells are no longer imposed, on every run: the engine stops recording and judging them, and the meta's `summonerSpells`, `championStatus.extraSpellSlots`, `levelSlots.spells` and the `spell` action are removed. A resting champion plays as usual when no other team champion can be picked (each resting or not owned in League), told by `championStatus.restWaived`. A new champion starts at 0 affinity; an admin's saved defaults are brought up once (`rules.revision`). A new free `order` action puts the team or the PC in the player's order. Double XP and gold objectives come back, rare (`eventChance` 10 %, `doubleXpShare` 30 % of those). Trades between two players' runs of the same queue, gold on either side: `GET runs/{id}/trade-partners`, `POST runs/{id}/trades`, `POST trades/{id}/{accept\|refuse\|cancel}`, one every `tradeEvery` (5) games; the champion given stays in its run as `traded`, and a run never receives a champion it has had; migration `Added_PokelolTrade` (table `PokelolTrade`). |
| **8.10.0** (2026-12-13) | Code audit. Anonymous refreshes (`PATCH lol/Summoner/{id}`, `ranks`, `PATCH val/player/{id}`, `ranks`) are throttled per resource, 2 min per account and 5 min for the crew, serving stored data meanwhile. `keycloakId` is written for `gameon_admin` only and `fullName` for signed-in users only, wherever a player is embedded. An invalid token on a public route is read as anonymous. A text too long or empty answers 400 with the field (no more 500), a picture over 5 MB answers 413, an unreadable `queues` 400, `PATCH lol/Summoner/{id}` on an unknown player 404 and `GET /Player/me` without a player 401. Game replacements run in a transaction, a failing crew account no longer stops the others, every `GET` stops when the client leaves, the HenrikDev limiter is exact and Riot 429s are retried once. Valorant KAST trades need a teammate of the victim and Riot's ace ceremony wins over the kill count. Every package on its latest .NET 10 release (runtime 10.0.16 fixes CVE-2026-128145), migration `RemoveValGameIsCompletedDefault`, `LLM_PROVIDER` defaults to Groq and refuses an unknown value. |
| **8.9.0** (2026-12-12) | PokeLoL serves what the fronts used to work out: the meta's `levelSlots` (extra item and spell slots by level) and `summonerSpells` (the spells a run may allow, with their Data Dragon IDs); on each living champion's `championStatus`, `extraItemSlots`, `extraSpellSlots`, `eggWait` and `eggParent`; `GET lol/pokelol/runs/{id}/eggs/preview?parents=…` (what an egg from these parents could hatch, refused like the buy). Every PokeLoL refusal now answers `{ message, code }` (`PokelolErrorCodes`: `run_changed` for a run changed since it was read, `queue_taken`, `nothing_to_undo`…), and a toast says `shiny`. All additive. |
| **8.8.1** (2026-12-12) | PokeLoL: a run is shown as outdated (`outdated`) only when created before the last major rules version (`PokelolEngine.LatestMajorVersion`, version 2). A minor version, such as version 3 and its retouched values, no longer flags the runs already going. |
| **8.8.0** (2026-12-12) | The changelog leaves the API: the `Changelog` routes and `latestChangelog` in `GET Common/home` are gone, and migration `Removed_Changelog` drops the table. Each front now ships its players' changelog with its bundle; the API's is this table and the GitHub releases. GameOn! Front must stop calling those routes before this version is deployed. |
| **8.7.0** (2026-12-12) | PokeLoL rune pages as League builds them: the meta gives each tree's rows (`rows`) and the shards by row (`shardRows`); from rules version 2 the level 2 change (`keystone`) takes the whole new `page`, checked by `PokelolRunePages` (keystone and one rune per row of the primary tree, another tree for two runes from two rows, a shard per row) — a keystone alone, which left the old tree's runes under it, is refused. An admin edit that changes a page is checked the same way. |
| **8.6.0** (2026-12-12) | PokeLoL admin: `GET lol/pokelol/admin/runs` (every run, any status), `GET lol/pokelol/admin/runs/{id}` (a run and its whole document) and `PUT lol/pokelol/admin/runs/{id}` (replaces the document, for the cases the rules did not foresee), `gameon_admin` only. The edit is refused (409) when the run's document changed since it was read (`revision`, a fingerprint of it: a sync rewrites an active run every few minutes) or when it would make two runs played in one queue, checked so the engine can read it back (`PokelolAdminEdits`: identity and mode kept, statuses, team and PC, levels, nothing negative), drops the undo point and is written in the run's journal (`admin`). |
| **8.5.0** (2026-12-12) | PokeLoL: the champions an account owns in League, sent by the desktop app with the skins (`champions` on `POST lol/pokelol/me/skins`, stored in `PokelolProfile.OwnedChampions`; migration `Added_PokelolProfileOwnedChampions`) and returned on a run as `ownedChampions` (null while unknown). New rule `unownedHalfDecay` (new runs only): a champion not owned loses one affinity point every other game it is not played (`halfDecay` on the champion). |
| **8.4.0** (2026-12-12) | PokeLoL: `GET lol/pokelol/games` links crew games to the runs that recorded them (the runs of the accounts that played them, open at the time; 50 match IDs per call, optionally one account), with each game's record in the run. |
| 8.3.0 (2026-12-12) | PokeLoL rules version 3 for new runs: affinity up to 3, sad after 6 games at 0 affinity then 10 / 20 / 50 % of leaving before the 10th, the drop chance +1 % per kill on the same champion, assists rolling for drops in a support game (live too, with desktop app 1.3.0); no more double XP or gold objectives for any run; a leaderboard score (games survived × queue × average elo). Older runs keep their rule values. |
| 8.2.1 (2026-12-12) | PokeLoL: a placement game lost without a round open no longer opens one; the assistants' instructions rewritten into a single `AGENTS.md` |
| 8.2.0 (2026-12-10) | PokeLoL players' feedback: five capture games in placement, the next ten games announced, a lenient build check, the role-bound item (migration `Added_LoLGameParticipantRoleBoundItem`), the live build for the desktop app's overlays |
| 8.1.0 (2026-12-09) | PokeLoL rules version 2, summoner spells kept on every participant (migration `Added_LoLGameParticipantSummonerSpells`), Garage as S3 storage |
| 8.0.0 (2026-12-09) | The League client through the JungleDiff desktop app: exact LP per game (`LoLGameClientRankReport`, migration `Added_LoLGameClientRankReport`), custom games sent by players, skins per account, `BACKGROUND_JOBS_DISABLED` |
| 7.13.0 (2026-12-07) | PokeLoL; NuGet packages updated |
| 7.x | Valorant (HenrikDev), rAImmus the AI coach, LP per game, the LoL home and records, admin routes |

## 🤝 Can I use it?

The repository is public: you can clone or fork it for your own site. Just credit me somewhere, as a
thanks for the work :)

Questions? Reach me through my [portfolio](https://www.valentinvirot.fr). Have fun!
