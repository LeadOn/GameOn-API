# GameOn! API — instructions pour les agents

Source unique des instructions des assistants de code (Claude Code, Copilot, Cursor…). `CLAUDE.md` ne fait
que l'importer : c'est **ce fichier** qu'on modifie.

## Le projet

Back-end ASP.NET Core (.NET 10) en production (`https://gameon-api.valentinvirot.fr`) qui suit « le crew »,
un groupe fermé de joueurs, sur trois jeux, et sert trois fronts :

| Front | Jeu | Routes |
| --- | --- | --- |
| [GameOn! Front](https://github.com/LeadOn/GameOn-Front) (`gameon.valentinvirot.fr`) | FIFA / EA FC + contenu commun | `fifa/...`, `Player`, `Platform`, `Highlight`, `Common` |
| [JungleDiff](https://github.com/LeadOn/Jungle-Diff) (`junglediff.fr`) + son appli desktop | League of Legends | `lol/...` |
| [PeekDiff](https://github.com/LeadOn/PeekDiff) (`val.junglediff.fr`) | Valorant | `val/...` |

Un seul royaume Keycloak : un `Player` est le même dans les trois jeux. L'appartenance au crew (`InCrew`),
l'archivage (`Archived`) et les smurfs (`PrimaryPlayerId`) vivent sur `Player` et valent pour tous les jeux.

**L'API n'a pas de changelog** (table `Changelog` retirée le 2026-12-12) : celui des joueurs vit dans chaque
front, livré avec son bundle ; celui de l'API, ce sont le tableau « Versions » du README et les releases GitHub.
Ne pas le remettre en base.

Le README décrit les fonctionnalités, la configuration (variables d'environnement) et le lancement : ne pas
le dupliquer ici.

## Architecture

```
GameOn.Presentation       contrôleurs, Program.cs (auth, CORS, Swagger), attributs (PokelolErrors)
GameOn.Application        features CQRS par jeu, services purs, jobs de fond
GameOn.Domain             entités EF
GameOn.Persistence        GameOnContext (EF Core 10, SQL Server), migrations
GameOn.External           clients tiers : Riot, Data Dragon, CommunityDragon, OP.GG, Riot Universe, HenrikDev, LLM, S3
GameOn.Common             DTOs, interfaces (dont IApplicationDbContext), exceptions
GameOn.Application.Tests  xUnit
```

Références réelles entre projets (ce n'est pas un oignon pur, ne pas « corriger » sans le demander) :
`Domain → External` (`LoLGameParticipant` hérite de `ParticipantDto` de match-v5), `Common → Domain`,
`Application → Common, Domain, External`, `Persistence → Application`, `Presentation → Application, Common,
Persistence`.

### Flux d'une requête

`Controller → ISender.Send(Command/Query) → Handler → IApplicationDbContext`.

- Les handlers travaillent sur `IApplicationDbContext` (dans `GameOn.Common/Interfaces`), **jamais** sur
  `GameOnContext` directement. Il n'y a pas de repositories.
- Une route `GET` prend `CancellationToken cancellationToken` (`= default` derrière des paramètres optionnels) et
  le passe à `Send` : une lecture s'arrête quand le client abandonne. Une écriture ne le prend pas et va au bout
  (la plupart ne sont pas atomiques) ; une lecture qui écrit ne passe pas le jeton à son écriture (l'import Riot
  de `GetLastGamesPlayed`, celui de HenrikDev de `GetLastValGamesPlayed`).
- Une feature = un dossier `<Jeu>/<Domaine>/Commands|Queries/<Nom>/` avec `<Nom>Command|Query.cs` et son
  `Handler`. Les jeux : `FIFA`, `LeagueOfLegends`, `Valorant` ; le socle partagé dans `Common`.
- Une logique pure et testable (calcul, règle de décision) va dans une classe statique du dossier
  `Services/` de la feature, couverte par `GameOn.Application.Tests` (ex. `LoLGameRankChangeCalculator`,
  `LoLCustomGameImportPolicy`, `LoLClientAccountResolver`, le moteur PokeLoL).
- Chaque couche a son `DependencyInjection.cs` (Application, External, Persistence) : y enregistrer tout
  nouveau service, client typé ou job.

## Règles de code

### Erreurs et validation

- **Pas de middleware global d'exceptions, pas de FluentValidation.** Une exception non rattrapée répond 500.
- Un refus attendu est un **résultat**, pas une exception : le handler renvoie un statut typé (ex.
  `ImportCustomLoLGameOutcome`, `ReportLoLGameClientRankResult`) que le contrôleur traduit en 400 / 403 /
  404 / 409. Exception : PokeLoL lève `PokelolEngineException` (message en français + code), traduite par
  `[PokelolErrors]`.
- Pas de `try/catch` pour formater une erreur. Seul cas toléré : transformer une erreur précise en issue
  normale (doublon d'insertion entre deux requêtes simultanées) — jamais pour masquer une panne.
- Le handler valide son entrée lui-même, au début. **Toute chaîne qui finit dans une colonne bornée est
  bornée ou passée par une liste blanche avant `SaveChanges`** : sinon c'est un 500, et l'appli desktop
  retente en boucle. La longueur vient de la constante de l'entité (`Player.NicknameMaxLength`…), que lit
  aussi `GameOnContext`. Ce qu'une personne a tapé est **refusé** (`TextBounds.Problem`, résultat `InputResult<T>` ou
  statut du handler, 400) ; ce qu'une machine envoie (claims du jeton, charge du client LoL) est **coupé**
  (`TextBounds.Clip`). Un nom de fichier envoyé ne sert jamais de nom stocké (`PictureFiles.Extension`).
- Les appels externes en échec lèvent `ExternalApiException` (statut, route expurgée de la clé, corps).

### Style

- StyleCop.Analyzers 1.3.180 sur tous les projets (`stylecop.json` par projet). Le build doit rester à
  **0 warning de code** : corriger, ne pas désactiver de règle.
- **Tout commentaire de code est en anglais** (`//`, `///`, libellé d'un `#pragma warning`, scripts de
  `scripts/`). Piège : le quick-fix français de Visual Studio recopie le message Roslyn traduit — utiliser le
  libellé anglais (`// Dereference of a possibly null reference.`).
- Les **chaînes destinées aux joueurs restent en français** (messages PokeLoL, prompt et brief du coach,
  textes par défaut). Ce fichier et le README sont en français et en anglais respectivement.
- En-tête de copyright `LeadOn's Corp'` sur chaque fichier C#.

### Données et EF Core

- **Dates 100 % UTC** : `DateTime.UtcNow` partout, jamais `DateTime.Now` ni `.ToLocalTime()`.
  `GameOnContext.ConfigureUtcDates()` marque toutes les dates lues en `Utc`. Les découpages « au jour » des
  stats se font à l'heure de Paris (`Europe/Paris`), explicitement.
- **Migrations** : `dotnet ef migrations add <Nom> --project GameOn.Persistence --startup-project
  GameOn.Persistence`, avec `DB_CONNECTION_STRING` défini (une chaîne factice suffit : `add` ne se connecte
  pas ; `GameOn.Presentation` n'a pas `Microsoft.EntityFrameworkCore.Design` et refuse d'être le projet de
  démarrage). `migrations remove` se connecte, lui : sans base, supprimer les fichiers et restaurer le
  snapshot à la main. Puis **remettre `// <auto-generated />` en première ligne du `.cs` de migration**
  (EF ne le met que dans le `.Designer.cs`, et StyleCop déborde sans lui). Elles ne s'appliquent pas au
  démarrage : c'est l'utilisateur qui les applique.
- Une colonne `bool` à défaut CLR `false` : ne pas lui mettre de `HasDefaultValue(true)` (EF omet de
  l'`INSERT` une valeur égale au défaut CLR, même si la propriété est initialisée à `true`). Cas réels :
  `Player.InCrew`, `false` pour tout nouveau compte ; `ValGame.IsCompleted`, un match inachevé stocké comme terminé.
- Les champs Riot non déclarés dans un DTO sont **silencieusement ignorés** à la désérialisation (Newtonsoft
  sans `MissingMemberHandling`) : un champ manquant ne fait pas d'erreur, il vaut 0.
- **Identité d'un joueur dans les réponses** : `PlayerIdentityJson` (modificateur System.Text.Json branché dans
  `Program.cs`) n'écrit `KeycloakId` qu'aux `gameon_admin`, `FullName` et `PokelolAccess` qu'aux utilisateurs connectés, sur
  `Player` et `PlayerDto`, où qu'ils soient embarqués. Ne pas les masquer route par route, ni par `[JsonIgnore]` :
  les pages admin les lisent et `PATCH /Player` réécrit `keycloakId` avec ce qu'il reçoit. Un nouveau champ
  privé d'un joueur s'ajoute à `PlayerIdentityJson.CanSee`.
- **Remplacer une game** (`UpdateLoLGame`, `ImportCustomLoLGame`, `UpsertValorantMatches`) passe par plusieurs
  `SaveChanges`, dans l'ordre qu'imposent les FK `Restrict` : on ne les fusionne pas, on les enveloppe dans
  `IApplicationDbContext.BeginTransactionAsync` (une transaction par game, ouverte **après** les appels HTTP,
  commitée avant les recalculs idempotents comme les LP). Un rollback ne nettoie pas le change tracker : qui
  attrape l'échec ne réenregistre pas avec le même contexte (un scope par élément).

## Pièges du domaine

### League of Legends (Riot)

- **Un PUUID Riot est chiffré par clé d'API.** Une base remplie avec une autre clé (dev, clé régénérée) fait
  répondre `400 Exception decrypting` à tous les endpoints `by-puuid`. En prod la clé ne tourne pas.
- **Un 403 de match-v5 ne dit pas s'il vise la partie ou la clé** (Riot le documente ainsi). `LoLMatchFetcher` ne le
  retient contre la partie (`riot_refused`, 422, définitif pour l'appli desktop) qu'après un triple contrôle : refus, partie
  témoin servie par la même route, nouveau refus. Tout doute répond 503, pour que l'appli réessaie. Une partie n'est
  enregistrée qu'une fois lue en entier (`UpdateLoLGame`), chacune dans son propre scope ; dans un lot, seuls un 429, une
  clé douteuse ou un réseau coupé arrêtent les suivantes (`LoLGameImportFailure.StopsBatch`). Les codes de
  `LoLGameImportFailure` sont un contrat avec les fronts : en ajouter, ne jamais en renommer.
- **Le client LoL (LCU) ne connaît pas ce PUUID** : il donne un UUID de 36 caractères. Les comptes venus du
  client se retrouvent par Riot ID (`LoLClientAccountResolver`), puis on stocke le PUUID de la base.
- **Les LP par partie n'existent pas chez Riot** : déduits de deux snapshots de rang consécutifs
  (`LoLGameRankChangeCalculator`), ou du relevé exact envoyé par l'appli desktop (`LoLGameClientRankReport`,
  plafonné à 500 LP sur une victoire pour les sauts de divisions Ranked Rush, 100 LP sur une défaite).
  `RankChange == null` veut dire « inconnu », jamais 0.
- **Garde-fou « zéro donnée »** : un award ou un brief ne s'appuie jamais sur une valeur à 0 (champ Riot mort
  comme `BountyLevel`, donnée absente d'une custom) — sinon on sacre un joueur au hasard.
- Les **customs** ne sont pas sur l'API Riot : elles viennent du client (`custom/client`, `custom/import`,
  `scripts/fetch_custom_games_lcu.py`), au format match-v4 (pas de `challenges`, timeline pauvre). Elles sont
  exclues des records (`ExcludedQueueTypeKeywords`, mots-clés français compris : « personnalis »,
  « entraînement »).
- **Coach IA (rAImmus)** : génération **à la demande uniquement**, derrière une file en mémoire
  (`LoLCoachQueue`, consommateur unique `ProcessLoLCoachQueueJob`). La table `LeagueOfLegendsGameCoachReport`
  est un cache, pas un journal. Bumper `LoLCoachPrompt.Version` à chaque changement de prompt. Le schéma de
  réponse est du JSON Schema nu ; chaque provider l'adapte chez lui (`GroqLlmService.Harden`). Le free tier
  Gemini (20 requêtes/jour) est inutilisable : Groq est le provider retenu.
- `GET lol/live` : spectator-v5 derrière `LoLLiveGameCache` (un appel par compte et par minute au plus) — il
  n'existe aucun autre limiteur de débit devant Riot.
- **Rafraîchissements anonymes** (`PATCH lol/Summoner/{id}` et `ranks`, `PATCH val/player/{id}` et `ranks`) :
  ouverts à tous les visiteurs, voulu par les fronts. `RefreshThrottle` (en mémoire) leur impose un délai **par
  ressource** — 2 min par compte, 5 min pour le crew — pendant lequel les données stockées sont servies sans
  appeler Riot ni HenrikDev. Par ressource et pas par IP : les fronts appellent l'API depuis leur serveur, tous
  les visiteurs partagent une IP. Le contrôleur pose `ApplyCooldown` sauf pour `gameon_admin` ; jobs et autres
  handlers ne le posent jamais. `GET lol/match/player/{id}` importe les dernières games de Riot avant de lire, au
  plus une fois par 2 min et par compte, sous sa propre clé (`LoLGames`) : ouvrir un profil ne doit pas bloquer
  son bouton de rafraîchissement.
- **Saisons classées et reset des rangs** : la clé est le `seasonId` de Riot, qui numérote les **splits**
  (`LoLSeason`, 1 à 24 semés par la migration d'après le client ; 23 = 2026 split 3, 24 = 2027 split 1). Les remises
  à zéro ont varié : par split en 2023 et 2024, par an en 2025, 2026 et 2027. `LoLSeason.RankedSeason` regroupe les
  splits d'une même saison classée — écrit à la main, jamais déduit. Un split que le catalogue ignore est ajouté
  depuis le rapport du client (`LoLSeasonCatalog.FromClient` : un split 1 ouvre une saison, un suivant rejoint celle
  d'avant) et les admins peuvent gérer le catalogue via `GET`/`PUT lol/Ranked/seasons/catalog`. Chaque snapshot de
  `LeagueOfLegendsRankHistory` porte son `SeasonId` (`LoLSeasonResolver`, backfill SQL sur `StartsOn <= CreatedOn`,
  donc le trou de 12 h inter-splits reste sur le split qui finit). Le rang courant (`LeagueOfLegendsSoloRank`/Flex,
  PokeLoL) est filtré sur la `RankedSeason` active (basculée au `StartsOn` de la nouvelle saison : renvoie `null`
  avant placement sans ligne fictive `UNRANKED`) et tous les deltas LP (Home via `LoLHomeLpCalculator`, 7 j ladder,
  `EmotionalElevator`, `FillGaps`, PokeLoL) coupent aux frontières de `RankedSeason` (et sur baisse de `Wins`/`Losses`).
- **Ce que le client dit d'un compte** (`POST lol/Summoner/client-profile`) : l'honneur et, par file, le pic du
  split en cours, la fin et le pic du split précédent (« previous » du client = le split d'avant, pas la
  saison). `LoLClientProfilePolicy` refuse avant l'enregistrement tout ce qui ne tiendrait pas en base (400,
  définitif pour l'app) ; « NA », vide, NONE, UNRANKED veulent dire « rien ». `LoLRankedSeasonMerger` remplace
  une ligne `client` ou `opgg`, **jamais une ligne `admin`**, garde la valeur stockée quand le client n'en donne
  pas, et ne touche à rien quand on lui renvoie le même relevé. Une division est stockée à la league-v4 (« I »
  dès Master), affichée nulle.
- **`GET lol/Summoner/{id}/seasons` calcule, il ne stocke pas** : le pic d'un split est le plus haut de sa
  ligne et des snapshots de rang pris dans ses dates ; le plus bas d'une saison ne vient que des snapshots.
  JungleDiff (`LeagueOfLegendsRankHistory` et matchs classés `420`/`440`) prime sur `opgg` dès qu'il est au
  moins aussi récent ou complet (égalité de pic, fin plus récente, V/D Riot en direct, champion principal par
  file quand ≥ 90 % des games ou plus de parties) ; `admin` et `client` restent prioritaires au-dessus.
  Chaque valeur dit sa source (`client`, `admin`, `opgg`, `snapshots`) : les fronts ne recalculent rien.
- **Import historique OP.GG** (`POST lol/Ranked/seasons/import-opgg`, admin) : passe par le serveur MCP public
  d'OP.GG (`https://mcp-api.op.gg/mcp`, `IOpggSummonerService`, `OPGG_REGION` = `EUW` par défaut ; réponse en
  notation compacte `class …` parsée par `OpggMcpNotationParser`). Remplit les saisons manquantes
  (`LoLRankedSeason`, avec W/L et champion le plus joué) sans jamais écraser `admin`, ni `client` (complète
  seulement les champs manquants), ni (par défaut) les fins de split déjà couvertes par les snapshots
  JungleDiff (`LoLOpggSeasonMapper`). Complète aussi les `SeasonId` nuls de `LeagueOfLegendsRankHistory` par
  défaut (`backfillRankHistorySeasons=true`). Un scope DI isolé par joueur pour qu'un échec n'empoisonne pas
  la suite.
- **Maîtrise et défis** : `RefreshLeaguePlayerExtrasJob` (6 h) remplace les lignes de maîtrise d'un compte et
  pose ses défis sur `Player`. Le nom du titre vient du `challenges.json` français de CommunityDragon, clé
  `itemId` du titre (hypothèse : c'est ce que `preferences.title` de challenges-v1 renvoie ; un titre inconnu
  reste sans nom plutôt qu'avec un autre). La collection (`collection`) ne relit que `PokelolProfile` : aucune
  donnée en double.
- **Notation des parties et MVP/ACE** (`LoLGameParticipantStatCalculator`, v2 depuis la 8.17.0) : 5 piliers
  orthogonaux sur 10 (`CombatScore`, `ImpactScore` multi-canal Offensif/Frontline/Enchanteur, `LaneScore` à
  14 min face au vis-à-vis, `EconomyScore`, `MacroScore` objectifs + vision) pondérés par rôle (+ profil ARAM /
  sans rôle), normalisés par sigmoïdes sans plafonnement brutal, et départagés de façon déterministe
  (`Rating` → `KillParticipationPercent` → `Kda` → `GoldEarned`). Dégradation propre sans `Challenges` ni
  timeline (customs) : les totaux bruts déjà stockés sont préservés et les piliers absents (`LaneScore`,
  `MacroScore`) restent `null` avec redistribution de leur poids. Recalcul hors ligne sans appel Riot via
  `POST lol/Match/stats/recompute` (`since`, `playerId`, `matchId`, admin).

### Valorant (HenrikDev)

- HenrikDev, pas Riot (pas de clé de prod Valorant). Quota **30 requêtes/min par clé**, tenu par
  `HenrikDevRateLimitHandler` (état singleton, priorité basse pour les tâches de fond). ⚠️ La clé locale est
  celle de la prod : tester en local consomme le quota du job de prod.
- **`LastChange` de Riot n'est pas l'écart réel de RR** (protection de rang, promotions) : utiliser
  `RrDelta` (`ValorantRrDeltaCalculator`), `LastChange` seulement en repli.
- Parties comptées dans les stats : `ValStatsQueueFilter` (pas de custom, deathmatch, TDM). Les taux sont
  calculés sur les totaux, pas en moyenne de moyennes.

### PokeLoL

- **Un seul nom partout** (2026-12-22) : PokeLoL pour les joueurs, `Pokelol` dans le code et les tables, `lol/pokelol` pour
  les routes, `pokelol` dans les commits. Aucun autre nom, ni dans un fichier, ni dans une branche, ni dans un commit.
  Les migrations déjà appliquées ont été renommées avec le reste (ID compris) : une base d'avant la 8.16.0 passe d'abord par
  le script SQL ponctuel de l'utilisateur (hors dépôt), sinon EF les croit à appliquer.
- **Fermé par défaut** (2026-12-22) : `POKELOL_OPEN_SINCE` (une date) l'ouvre ; sans elle, `[PokelolOpen]` répond 404
  (`closed`) sur tout le contrôleur sauf les routes `[PokelolAlwaysOpen]` (`me/skins`, que lit aussi la collection du
  profil) et `SyncActivePokelolRuns` ne fait rien. C'est une date et pas un booléen exprès : une run ne prend aucune
  game finie avant (`PokelolOpening.GamesSince`), sinon la réouverture lui ferait rattraper d'un coup, morts comprises,
  toutes celles jouées pendant la fermeture. Tout nouveau code qui fait avancer une run passe par là. JungleDiff a son
  propre interrupteur (`NUXT_PUBLIC_POKELOL_ENABLED`) : les deux s'ouvrent ensemble, l'API d'abord.
- **Réservé aux joueurs autorisés** (2026-12-22) : une fois ouvert, PokeLoL ne répond qu'aux joueurs dont
  `Player.PokelolAccess` est vrai, donné un par un par un admin (`PATCH /Player/{id}/pokelol?allowed=`, espace admin de
  JungleDiff) ; `false` pour tout le monde au départ, crew et admins compris. Il se lit sur le compte qui se connecte, jamais
  sur un smurf. `[PokelolOpen]` répond 404 (`no_access`) à tous les autres, visiteurs compris, en lecture comme en jeu ;
  seules exceptions, les routes `[PokelolAlwaysOpen]` (sans accès, `me/skins` enregistre les skins, répond 204 et ne touche à
  aucune run) et, pour un admin, celles que marque `[PokelolAdminPass]` (`admin/runs`
  et `meta`). La synchro de fond laisse les runs d'un joueur sans accès, qui n'est plus proposé aux échanges, et
  `PokelolAccessSince` (posé par `PokelolAccess.Set`, jamais à la main) entre dans `GamesSince` : un accès rendu ne fait
  rien rattraper. Un nouveau code qui lit ou fait avancer les runs des autres filtre sur `PokelolAccess`.
- Moteur pur et statique dans `LeagueOfLegends/Pokelol/Engine/`. Une run est un document JSON (`state`) ;
  `undo_state` garde l'état d'avant la dernière game.
- **Hasard** : deux sources, selon ce que le tirage suit.
  - **Ce qui découle d'une game** (capture, drop, shiny d'un kill, départ après la tristesse) ou peut être
    recalculé : `PokelolRandom.Hash01` et une graine textuelle (`shiny:{gameId}:{clé}`). La même game donne le même
    tirage dans tous les onglets et pendant/après la partie.
  - **Une action ponctuelle du joueur dont le résultat est enregistré aussitôt, sous le verrou de la run**
    (starters, tour ou relance de roue, objectifs et éclosion d'un œuf, évolution, ouverture d'un coffre) : `ctx.Rng`
    (`PokelolContext`), jamais un `new Random()` dans le moteur (un test peut y mettre une graine fixe). Pas de
    `Hash01` ici : une graine connue (ID de roue, numéro de game) rendrait le tirage prévisible depuis un front.
- **Règles versionnées** : une règle de la v2 se teste contre la constante `PokelolEngine.RulesV2`, **jamais**
  contre `CurrentVersion` (qui ne sert qu'à tamponner une run neuve). Une run n'est marquée « ancienne version »
  (`Outdated`, `PokelolEngine.IsOutdated`) que sous `LatestMajorVersion` : une version **mineure** (v3 : des valeurs
  retouchées) bumpe `CurrentVersion` seul ; ne déplacer `LatestMajorVersion` que pour une version qui change la
  façon de jouer une run (la v2, la v5, puis la v6). Une run existante ne doit jamais casser :
  les réparations (`UpgradeRun`, `Repair…`, `EnsureKits`) sont **idempotentes** et s'appliquent à la lecture.
- **Une règle peut aussi vivre dans les valeurs** : les règles sont stockées entières dans chaque run. Une
  nouvelle mécanique est un champ **nullable** de `PokelolRules` (null = comportement d'avant), rempli pour les
  seules runs neuves par `PokelolRuleBook.FillNewRules` (création de run et règles par défaut d'un admin, jamais
  les règles d'une run existante). La v3 (2026-12-12) en est faite : `KillDropStep` (+1 % par kill de plus sur
  le même champion), `SupportAssistDrops` (les assists tentent le drop en game support, après les kills),
  `LeaveChances` (10 / 20 / 50 % de départ après la tristesse), affinité max 3, triste à 6. Une valeur par
  défaut changée dans `PokelolRules` ne touche que les runs neuves. La v4 (2026-12-13, mineure) : `AffinityStart` à 0
  (1 avant) ; les défauts qu'un admin a enregistrés sont remontés une fois par `FillNewRules` (`Revision` <
  `PokelolRuleBook.RulesRevision`), puis gardés tels qu'il les règle.
- **La v5** (2026-12-22, majeure) vit dans `Engine/PokelolEngine.Adventure.cs` et ne touche aucune run plus ancienne :
  - **Skins** : un champion arrive avec son skin de base (`NewSkin`), un shiny avec le plus cher de tous, possédé ou
    non, le plus récent à prix égal. Un drop garde le skin de la victime si le joueur le possède (`CapturedSkin`,
    inchangé).
  - **Évolutions** : `EvolutionOffer` (niveau `FirstEvolutionLevel`, puis le dernier niveau) liste les skins tirables — la moitié
    la moins chère des skins possédés, puis la plus chère, sans celui qu'il porte — ou dit pourquoi elle attend
    (`Problem`) : sans skin possédé du champion, pas d'évolution. Le tirage est un **secret pour les
    joueurs** : aucun texte ne parle de prix et la liste n'est pas envoyée au front. Les skins gagnés restent dans
    `EvolvedSkins` ; l'action `skin` (`WearSkin`) l'habille du skin de base ou d'un de ceux-là, jamais d'un autre. Un shiny n'évolue pas avant la v6. Plus de 2e vie : `PreEvolution` et `Devolve` ne servent qu'aux runs d'avant.
  - **Prix des skins** : Data Dragon n'en donne pas. `Services/PokelolSkinValues.json` (livré, régénéré par
    `scripts/generate_pokelol_skin_values.cs` : prix boutique de Meraki, sinon la rareté de CommunityDragon), complété à
    l'exécution par la rareté pour les skins sortis depuis. Data Dragon liste aussi les **chromas**, sans image : passer
    par `DataDragonChampion.RealSkins`, jamais par `Skins`, pour choisir un skin.
  - **Accès au PC** : un changement d'équipe toutes les `PcAccessMin` à `PcAccessMax` games (8 à 14, 7 à 12 depuis la v6, tiré sur
    `LastPcAccess`) ; la run dit dans combien de games (`PcIn`), jamais si le PC sera piégé.
  - **Coffres** : un objectif réussi ajoute un `PokelolLootBox` ; l'action `loot-open` tire son objet
    (`PokelolRuleBook.Loot`, jamais vendu) : boisson (repos), baie (négligence), clé du PC, Poké Ball, parfum de capture.
  - **Poké Ball** : armée (`BallArmed`), elle capture le premier champion tué absent de la run. L'ordre vient de la
    timeline (`FirstKillAt`) ; celui que le statut live a vu en premier (`LiveSkins.BallKey`) l'emporte, pour que la fin
    de game dise la même chose que l'overlay.
  - **Team Rocket** : `RocketStrikes`, rare (`RocketChance`), sur une case sans événement, une attaque à la fois et
    `RocketTruce` games d'écart. Les champions volés gardent leur place dans l'équipe avec le statut `stolen` et
    perdent de l'affinité sans jamais partir. Il reste toujours quelqu'un à jouer, possédé dans
    League quand la liste est connue (`PokelolRuleBook.CanPick`) : sinon pas d'attaque, et si le dernier possédé tombe les
    volés reviennent. Avant la v6, une victoire à la 1re game les ramène, sinon la durée tirée (3 à 6 games). Depuis la v6, le vol dure
    1 à 3 games, puis la suivante est le **sauvetage** (`Rescue`) : gagnée, ils reviennent ; perdue, la durée est retirée (`Since`
    repart). La durée tirée n'est **jamais servie au front**. Un code qui filtre sur `alive` doit se demander quoi faire de
    `stolen`.
- **La v6** (2026-12-29, majeure) vit dans `Engine/PokelolEngine.Health.cs` et ne touche aucune run plus ancienne :
  - **Équilibrage du 2026-12-30** (9.1.0, révision 7 ; Potion à 150 en 9.2.0, révision 8, puis à 100 en 9.3.0, révision 9 ; 25 or par défaite, révision 10 ; PC toutes les 7 à 12 games et piégé une fois sur dix, révision 11) : `PokelolRuleBook.Rebalance` l'applique une fois aux défauts d'un admin et,
    **à la demande de l'utilisateur**, aux runs v6 déjà commencées (`UpgradeRun`) ; ce qu'un admin règle ensuite reste. Une run plus
    ancienne n'y touche pas.
  - **Points de vie** : 50 par champion (`ChampionHp`), 25 de plus par évolution (`EvolutionHp`) : le maximum se lit par `MaxHp`, jamais
    dans `ChampionHp` seul. 2 perdus par mort, le double sur un critique (5 %), rien sur une
    esquive (5 %), le tout × 3 dans une défaite (`DefeatHpFactor`), × 2 pour l'ACE, le meilleur des perdants (`AceHpFactor`), × 5 dans un abandon (`SurrenderHpFactor`, lu
    dans `GameEndedInSurrender` du participant, faux sur une game importée avant le 2026-12-29). Avec un allié AFK (`AfkTeammate`, 9.3.0, lu dans `Challenges.HadAfkTeammate` de Riot), rien n'est multiplié, même dans un abandon. Une défaite ne tue plus d'elle-même ; à 0 PV le
    champion est mort, même dans une victoire (`DeathCause` = `hp`). `rec.Wounds` dit ce que la game a coûté. `Hp` est
    `null` sur une run plus ancienne. `DefeatKills` et `AffinityShiny` ne servent plus qu'aux runs d'avant.
  - **Statuts** (`Ailment`, un seul à la fois) : mourir contre un champion de `PokelolRuleBook.Ailing` peut empoisonner
    ou brûler (20 % par mort : 1 PV par tranche de 5 minutes jouées, pendant 3 à 5 games ; le poison n'agit que sur les games **jouées avec lui** et ne tue jamais, il laisse 1 PV ; la brûlure agit et se décompte aussi sur un champion qui ne joue pas, PC compris (`Burn`), et peut tuer) ou geler (20 % :
    impossible à jouer à la prochaine game qui compte). Gelé et au repos se testent ensemble par `IsOut` / `IsBlocked`.
  - **Soins** : Potion (30 PV depuis la 9.3.0, boutique et coffres, `LootOf`), Antidote, Anti-brûle, Antigel, Guérison (`fullRestore`, 9.3.0 : 40 PV et n'importe quel statut, 250 or, en boutique seulement), au PC aussi. Le **Rappel** est le
    seul retour possible : niveau gardé, affinité à 0, la moitié des PV. Le **Centre Pokémon** est sur le chemin toutes
    les 12 à 18 games (`CenterIn`, annoncé) : il soigne toute l'équipe, PV et statuts, pas le PC. Rare exprès : toutes les
    8 à 12 games, il effaçait les trois quarts des statuts et les soins ne servaient à rien.
  - **PC piégé** : 10 % des ouvertures (`PcIsTrapped`, jamais avec un PC vide) échangent l'équipe au hasard avec le PC au
    lieu de donner un changement d'équipe ; il reste toujours quelqu'un à jouer.
  - **Changements d'équipe** : à utiliser avant la prochaine game, sinon perdus (`LoseTeamChanges`), ticket et clé compris.
    Tout ce qui en donne passe par `GiveTeamChanges`.
  - **Région et météo** (`Engine/PokelolEngine.Regions.cs`, 9.4.0) : chaque région aime une météo et en craint une autre, pour le champion **joué**
    seulement (`RegionEffect`). La région est écrite sur le champion dès qu'elle est connue (`LearnRegions`) : elle ne dépend plus d'un site de Riot ensuite.
  - **Choix fait pendant une game** : il ne vaut qu'à partir de la suivante, comme `PathOf` pour un chemin. L'orage de la grotte (`SkyOf`), la capture
    des hautes herbes (`EventOf`, `RoundsFor`) et un objet confié (`HeldIn`) se lisent avec l'heure de lancement (`LaunchedOn`), jamais directement
    sur `run.Weather`, `run.NextEvent` ou `champion.Held` : sinon une game déjà perdue se sauve en cliquant avant la fin.
  - **Carrefours** (`Engine/PokelolEngine.Crossroads.cs`, 9.4.0) : toutes les 6 à 9 games (`Rules.CrossroadsMin` / `Max`), deux chemins sur cinq, choisis par l'action `path` avant la prochaine
    game, sinon l'équipe reste sur la route (`PassCrossroads`) ; `path` sans chemin refuse les deux tout de suite. La game garde les deux chemins proposés (`Fork`). Un chemin dure `PathGames` ; une game lancée avant le choix n'en fait pas partie (`PathOf`). Celui du
    Centre ne part jamais à moins de 8 games du dernier (`CenterTruce`), sinon les soins seraient gratuits.
  - **Objets tenus et marchand** (`Engine/PokelolEngine.Held.cs`, 9.4.0) : un par champion, un exemplaire de chaque par run, trois games au moins
    (`HoldItem`), perdu avec le champion s'il meurt. Jamais en boutique ni en coffre : l'utilisateur ne veut pas d'une run trop simple.
    Leur prix chez le marchand est dans `Rules.Prices` (`PriceOf`), sa fréquence dans `MerchantMin` / `Max`. Sur le chemin de la ville il attend au bout : il ne passe pas avant,
    jamais deux fois dans une game, ni sur une run qui vient de finir (`MerchantPasses` vient après `CheckRunOver`).
  - **Némésis** (`Engine/PokelolEngine.Nemesis.cs`, 9.4.0) : l'ennemi qui a le plus tué le joueur (5 fois au moins, `KilledMe`). `DeathAgainst` reste l'adversaire
    de ligne : règle voulue, à ne pas remplacer par le tueur.
  - **Runs déjà commencées** : le carrefour et le marchand y arrivent comme sur une run neuve (`JourneyUpgrade`), pas tous deux à la prochaine game.
  - **Demi-niveaux** : tout gain passe par `Learn`, compté en moitiés de barre.
  - **Météo** (`Engine/PokelolEngine.Weather.cs`, `dto.weather`) : tirée entre deux games (`WeatherChances`, plus l'effet pèse,
    plus elle est rare), elle dure 1 à 3 games et vaut pour la prochaine game quelle qu'elle soit. Soleil, pluie ou brouillard
    (`CommonWeathers`) reviennent au plus tard à la 3e, 4e ou 5e game après le dernier. Soleil et
    pluie soignent l'équipe avant chaque game, orage = critique à 15 %, neige = 5 % de geler par mort, blizzard = 1 PV par
    5 minutes, brouillard = game en Remplissage, esquive à 10 %. Une météo empêche le statut qu'elle combat (`WardedOff`) : pas de gel au soleil,
    pas de brûlure sous la pluie ni la neige (le blizzard, lui, n'empêche rien). Le front dit `Autofill` sur `me/live` quand le client l'a
    vu ; `false` seul prive la game de ses récompenses (`IgnoredFog`), `null` fait confiance.
  - **Annoncé avant d'agir** : une game lancée avant l'annonce (`Follows`, 5 minutes de marge pour la file et la sélection)
    ne fait pas perdre un changement d'équipe ni la Pension, et le brouillard ne lui demande rien. Elle subit pourtant la météo et l'use :
    sinon, un joueur qui enchaîne ses games gardait la même sans jamais la jouer.
  - **Pension** (`Engine/PokelolEngine.Daycare.cs`) : sur le chemin toutes les 15 à 25 games (`DaycareIn`), ouverte jusqu'à la
    prochaine game. L'action `daycare` y laisse deux champions sans maladie (`Parents`), statut `daycare` : ils gardent leur place, ne jouent
    pas, ne perdent rien, et reviennent après 3 à 5 games avec un œuf pondu au dépôt (les `Traits` n'existent que là). `AwayText`
    dit pourquoi un champion de l'équipe est absent (`stolen`, `daycare`) : un nouveau statut d'absence s'y ajoute.
  - **Œufs** : une game avec chaque parent (`ParentGoals`, `ParentGames`), gagnée ou perdue, puis l'œuf éclot. Un parent perdu
    (`Lost`), ou parti avant sa game, sort de `Roles`, `Regions` et `Pool` ; sans parent, tout champion peut éclore. Les
    champions de chaque parent sont relevés à la ponte (`PokelolEggParent.Pool`) : une synchro n'a pas les `Traits`.
  - **Classement** : `GetPokelolLeaderboardQueryHandler.Rank` met les runs d'anciennes règles après les autres, sans place
    (`Position` nul). `currentRuns` : les runs en cours du joueur, une par file au plus, la meilleure comprise.
  - **Or** : une victoire vaut 50, une défaite 25 et 25 de plus pour l'ACE (`AceGold`, 9.3.0, v6), rien d'autre que le MVP (50) et la série de 3 (20) ; les prix se lisent en victoires (2 la
    potion, 3 le Super Bonbon, 15 le Rappel). Le **Super Bonbon** (`candy`) donne un niveau par `GainLevels`, comme une victoire : cadeaux et paliers compris. « Place en plus » n'est plus vendue, à personne ; `SlotsBought` garde les places achetées avant. Un objet que les runs d'avant ne vendent pas porte `MinVersion`.
  - **Builds** : le 2e build arrive au niveau 5 et le changement du 1er au niveau 8 (`BuildPerkLevel`). Une game se joue avec
    un seul build et les objets en plus, jamais les deux mélangés (`PlayedKit`). Enregistrer le 2e build rouvre les objets en
    plus jusqu'à la game suivante du champion (`ExtraItemsOpen`). Un champion capturé sur un kill garde les objets finis
    de la victime, même aucun ; ses places vides se fixent en jouant, jamais avec un build trouvé en ligne.
  - **Niveaux** : jusqu'à 100 (`TopLevel`) ; les évolutions restent aux niveaux 5 et 10 (`EvolutionLevel`). Dès le 15, un niveau sur
    cinq donne un objet, le Rappel en dernier (`LevelGift`). Une défaite vaut un demi-niveau (9.3.0) : `HalfLevel` sur le
    champion, `Level` restant entier, et la deuxième le fait monter ; l'ACE gagne un niveau entier. Le double XP n'y change rien, un build ou un
    brouillard non respecté l'enlève, une game hors équipe n'en donne pas.
  - **Ordre des objets** : l'action `order-items` range un build (`kit`, `kit2`, `extra`), sans aucun effet sur les règles.
  - **Shiny** : 1 sur 250. Il évolue pour les PV seuls, sans changer de skin. Il suit les règles de tous (build, affinité, repos) mais ses kills capturent deux fois plus
    souvent (`ShinyDropFactor`) et il porte n'importe quel skin de son champion (`FreeSkins`). Les anciens passe-droits se
    testent par `IsPrivileged`, jamais par `Shiny` seul.
- **Tombes** (toutes versions, 9.4.0) : l'épitaphe (`PokelolEpitaphs`) est écrite une fois, à la mort, et ne dit que ce que la run a enregistré, sans genre. Une fleur par
  visiteur (`LeaveFlower`), jamais sur sa propre run ; une annulation garde les fleurs (`KeepFlowers`).
- **Pokédex** (`GET lol/pokelol/player/{id}/pokedex`, 9.4.0) : calculé depuis les runs, rien n'est stocké.
- **Sorts d'invocateur** : libres sur toutes les runs depuis le 2026-12-13 ; le moteur ne les enregistre ni ne les
  juge plus, et la méta ne les sert plus (`SummonerSpells`, `ExtraSpellSlots`, l'action `spell` retirés). Un ancien
  document qui en porte se lit encore : les champs inconnus sont ignorés.
- **Repos** : un champion à la limite d'affinité se repose (`IsBlocked`, 3 games depuis la v6, 2 avant : `RestGames`) — sauf si aucun autre champion de
  l'équipe ne peut être pris, chacun au repos ou non possédé dans League (`HasOtherPlayable`, avec la liste de
  `ctx.OwnedChampions` quand l'app l'a envoyée) : il joue alors normalement, et la run le dit
  (`ChampionStatus.RestWaived`). La même règle dit quand un repos commence.
- **Game hors équipe** (9.3.0, v6) : une game jouée avec un champion hors équipe compte quand aucun champion vivant de l'équipe
  n'était jouable (`PokelolRuleBook.MustPlayOffTeam` : banni, pris par un autre, non possédé, ou au repos / gelé avant la game). `rec.OffTeam`
  dit pourquoi et `rec.Uid` est nul : tout est gagné sauf les niveaux, personne ne perd de PV, et le reste de la run avance comme à
  chaque game (affinité, repos, météo). Du code qui lit une game valide ne suppose donc jamais un champion de la run. Les bans viennent de
  `LoLGameTeam.BannedChampionIds` (nul sur une game importée avant la 9.3.0 : personne n'est alors tenu pour banni) ; pendant la game, de
  `Unavailable` et `TeamBans`, que l'app a lus dans la sélection. **Un ban du joueur lui-même n'excuse rien** (règle de l'utilisateur, `Unpickable`) :
  Riot ne dit que le côté d'un ban, l'app dit lequel est le sien (`OwnBan`, retenu dans `LiveSkins`) ; sans elle, aucun ban de son côté n'excuse. Un pick adverse n'enlève un champion qu'en draft (`IsDraft`).
- **LP d'une game** : une game classée compte dès qu'elle est importée (victoire, niveaux, MVP, or, drops, capture) ;
  sans les LP de Riot (`RankChange`), elle est marquée `LpPending` et `PokelolEngine.SettleLp` lui rend ensuite son
  rang, les LP du champion, les rounds tous les `RoundEveryLP`, les badges et Challenger. Les games en attente se
  règlent dans leur ordre (`PokelolRunService.SettlePendingLp`, au début de chaque synchro), une game arrivée derrière
  attend derrière ; passé `LpWait` (20 min), la dernière game classée prend le rang relu après elle, les autres
  aucun ; un relevé pris après la game classée suivante du compte, même jouée pour une autre run, n'est jamais le sien
  (`PokelolLpSettlement.RankAfter`). La synchro de fond reprend une heure les runs finies pour régler leur dernière game,
  et une run finie ou de côté interroge encore Riot tant qu'une game attend (`NeedsRiot`). Un Challenger réglé en retard
  gagne la run même si une game plus récente l'a perdue ou si elle est de côté ; archivée, elle le reste. Une run Normale ou
  simulée n'attend jamais : ses points sont ceux du moteur.
- **Ordre de l'équipe et du PC** : `order` (`OrderChampions`, gratuit, gardé dans l'annulation) prend la liste
  entière dans son nouvel ordre ; une liste qui n'a pas exactement les mêmes champions est refusée.
- **Événements** : une game est une game de capture, un double XP, un objectif, ou rien. Un objectif paie un coffre dès
  la v5 (`Reward` = `loot`, sans avoir à gagner), de l'or avant. `PokelolRuleBook.DrawEvent` en tire un dans
  `EventChance` % des games (25 sur une run neuve, 10 avant la v5), dont `DoubleXpShare` % de double XP (30) ; le tirage est déterministe
  (`DrawEventFor`, sur l'id de la run et le nombre de games valides), donc `Upcoming` annonce les mêmes que ceux
  que la game portera. `UpgradeRun` en planifie un sur une run qui n'en a pas. Ces règles ne sont pas nommées
  `DoubleXpChance` : les anciens documents portent ce nom avec une autre valeur. L'objet qu'un objectif `item`
  demande fait partie du build pendant sa game (`WithoutObjectiveItem`, le build live) ; `ObjectiveItems` nomme ces
  objets en dur : le relire quand une saison en renomme ou en retire. La liste des événements est celle de
  l'utilisateur : n'en ajouter aucun sans qu'il le demande.
- **Échanges** : un champion contre un champion entre deux runs en cours (actives ou en pause) de deux personnes
  différentes, dans la même file, de l'or en plus d'un côté ou de l'autre. Une offre est une ligne de
  `PokelolTrade` (`pending`, puis `accepted` / `refused` / `cancelled`), pas un morceau du document : rien ne bouge
  avant l'acceptation. `PokelolTradeService` prend les deux verrous de run dans l'ordre des ids, relit l'offre,
  revérifie tout (`PokelolEngine.TradeProblem`) et applique `ApplyTrade` aux deux documents, qui perdent leur
  point d'annulation ; les autres offres en attente sur l'un des deux champions sont annulées. Le champion garde
  tout (niveau, builds, runes, shiny, surnom) sauf l'affinité (celle d'un nouveau champion, celle d'un shiny pour
  un shiny), son skin seulement si le receveur le possède, et prend un nouvel uid. Une run v5 n'a pas
  de 2e vie : un champion évolué dans une run plus ancienne y perd la sienne (`PreEvolution`), et son évolution compte
  comme la première des deux. Celui qui part **reste dans sa
  run**, statut `traded` (`TradedOn`, `TradedWith`), hors équipe et PC : un champion ne sort jamais du document
  (starter, résumé, journal et games le lisent). Un échange toutes les
  `TradeEvery` games valides par run (5, `LastTradeGame`, `TradeWait`). Refusés : un champion qui n'est plus là,
  parent d'un œuf en couvaison, un champion que l'autre a déjà eu, vivant, tombé, parti ou échangé (même `Key`,
  comme les roues, drops et œufs), plus d'or que la run n'en a. La run
  de son propriétaire porte `Trades` (en attente, puis répondues depuis moins de trois jours) et `TradeWait`.
- **Classement** : `Summary.Score` = games survécues × file (Normale 1, Flex 1,5, Solo/Duo 2) × elo moyen (Fer 1,
  +0,5 par palier, Challenger 5,5 ; 1 en Normale). Le meilleur run de chacun et le classement se trient dessus.
- **Games et runs** : une run garde ses games dans son document, il n'y a pas de table de liens.
  `GET lol/pokelol/games` (`PokelolGameLinks`) les retrouve à la lecture : les participants suivis de ces
  games, puis les runs de ces comptes ouvertes à ce moment (`StartedOn` ≤ fin, `EndedOn` ≥ début, à une heure
  près), lues pour confirmer par `MatchId`. Une run appartient au compte LoL qui la joue (`PokelolRun.PlayerId`),
  smurf compris. Les `Mates` d'une run restent calculés à part.
- **Administration** : `lol/pokelol/admin/runs` (`gameon_admin`) liste les runs, sert le document entier et le
  remplace (`PUT`) pour les cas que les règles n'ont pas prévus. `PokelolAdminEdits.Settle` vérifie seulement ce
  qui garde le document lisible par le moteur (identité, numéro, mode et version gardés, statuts connus, équipe et PC cohérents,
  niveaux bornés, rien de négatif) et règle ce qui en découle (compteur d'IDs, date de fin, ligne « admin » au
  journal) ; les règles du jeu ne sont pas rejugées. La modification passe sous le verrou de la run, est refusée
  (409) si le document a changé depuis la lecture (`Revision`, une empreinte du document : pas `UpdatedOn`, qu'une
  synchro réécrit toutes les quelques minutes sur une run active) ou si deux runs se joueraient dans une file, et retire le point
  d'annulation (un undo ramènerait le document d'avant). Une page de runes que la modification change doit être
  valide (`PokelolRunePages`) ; les autres ne sont pas rejugées. Pour monter explicitement une run existante vers une
  version de règles plus récente (`POST lol/pokelol/admin/runs/{id}/upgrade`), `PokelolEngine.UpgradeVersion`
  (`Engine/PokelolEngine.Migration.cs`) aligne `Rules` (`FillNewRules`), recalcule `Gold` au prorata réel des games
  comptées (repli sur le ratio `WinGold`), initialise les PV (50 vivants / 0 morts), recale `LastCenter`/`LastDaycare`/`LastPcAccess`,
  convertit les œufs en couvaison aux objectifs parents v6, remplit les kits de base manquants (ex. shiny) et journalise
  la migration ; la run rejoint alors le classement sous sa nouvelle version.
- **Pages de runes** : `PokelolRunePages.Problem` dit ce que League refuserait (rune majeure et une rune par rangée
  de l'arbre principal, un autre arbre pour deux runes de deux rangées, un fragment par rangée, `ShardRows`) ; les
  rangées viennent de Data Dragon (`DataDragonRuneTree.Rows`, servies par la méta). Dès la v2, le changement de
  niveau 2 (`keystone`) prend la page entière (`page`) : changer la rune majeure seule laissait sous elle les runes
  de l'ancien arbre, une page injouable. L'ajout de niveau 3 (`extra-keystone`) aussi (8.13.0) : une 2e page entière,
  `ExtraPage` (sa rune majeure dans `ExtraKeystone`), jugée entière comme celles des builds ; une 2e rune majeure
  choisie seule avant reste telle quelle. Une 2e page qui joue comme une page déjà imposée est refusée
  (`PokelolRunePages.Same`).
- **Objet de support** : `PokelolArchetypes.IsSupportItem` est la seule définition (un objet connu, ou un objet de
  voie qui rapporte de l'or : `GoldPer` et `Lane` ; Stormsurge porte `GoldPer` seul). La réparation
  `RepairSupportArchetypes` s'appuie dessus : changer cette définition change, à la lecture, l'archétype imposé des
  champions des runs en cours. Une game jouée support
  (`UTILITY` de Riot, la position de la game, jamais le rôle du kit) garde son objet de support quel que soit le
  build : ni jugé ni enregistré dans un build qui se remplit. Les drops sur assist lisent la même position.
- **Champions possédés** : seule l'app desktop les connaît ; elle les envoie avec les skins (`champions`, null =
  garder la liste d'avant, liste vide = ne possède rien) dans `PokelolProfile.OwnedChampions`. Une run les rend
  en `OwnedChampions`, null sans le contexte du propriétaire (réponse d'un undo comprise). La règle
  `UnownedHalfDecay` (runs neuves) fait perdre à un champion non possédé un point d'affinité une game sur deux
  (`HalfDecay`) ; sans liste connue, rien ne change.
- **Les fronts affichent les règles, ils ne les décident pas** : tout ce qu'un front devrait recalculer est servi.
  La méta donne `LevelSlots` (objets en plus par niveau, de `ExtraSlotsAt`) ; le
  `ChampionStatus` de chaque champion en vie, `RestWaived`, `ExtraItemSlots`, `EggWait` et `EggParent`
  (`PokelolRuleBook.EggWait` / `CanParentEgg`, ceux de l'achat d'œuf) ; `GET runs/{id}/eggs/preview?parents=`
  (`PokelolEngine.EggPreview`) ce qu'un œuf de ces parents pourrait donner, refusé comme l'achat — l'achat et
  l'aperçu partagent `EggParentOrFail` et `EggPool` : ne pas les dédoubler. Une règle qu'un front recopie est un
  champ à ajouter ici.
- **Codes d'erreur** : `[PokelolErrors]` répond `{ message, code }`. `PokelolEngineException` prend un code de
  `PokelolErrorCodes` (sinon celui de son statut : `refused`, `not_found`, `conflict`…) ; un
  `DbUpdateConcurrencyException` et la `Revision` périmée d'une modification admin sont tous deux `run_changed`.
  Les codes sont un contrat : en ajouter, ne jamais en renommer. Un toast porte `Shiny` (capture, drop, éclosion) ;
  son titre garde « ✦ SHINY ! » pour les fronts plus anciens.
- Les builds viennent d'OP.GG (`lol-api-champion.op.gg`), avec un instantané livré
  (`Services/PokelolBuildSnapshot.json`, régénéré par `scripts/generate_pokelol_build_snapshot.cs`).
- Data Dragon liste des copies d'objets d'autres modes sous des ids à 6 chiffres : seuls les ids < 10 000 sont
  des objets de la Faille.

### Exploitation

- **Une seule instance en prod** : les files (coach, Valorant), les verrous de run PokeLoL et les caches vivent
  en mémoire. Plusieurs conteneurs casseraient tout ça. Derrière le verrou, `PokelolRun.RowVersion` refuse une
  écriture faite depuis une lecture périmée (409 via `[PokelolErrors]`) : une run se relit **sous** son verrou
  et s'enregistre avant de le rendre. Ce qui vient d'un autre site (Data Dragon, OP.GG, Riot Universe) se lit **avant** de le
  prendre (`IPokelolRunService.WarmUp`).
- `BACKGROUND_JOBS_DISABLED=true` coupe tous les jobs de fond. **Obligatoire** pour toute instance lancée à
  côté de la prod sur la même base — un `launchSettings.json` local peut pointer sur la base de prod.
- Un job de fond attrape et logue l'erreur de chaque tick : une exception qui sort d'un `ExecuteAsync` arrête
  le job pour de bon (`BackgroundServiceExceptionBehavior.Ignore` dans `Program.cs`, filet qui évite d'arrêter
  tout l'hôte). Le filtre teste le jeton, **jamais le type** : `catch (Exception ex) when
  (!stoppingToken.IsCancellationRequested)`. Un timeout `HttpClient` est aussi une `OperationCanceledException` ;
  `when (ex is not OperationCanceledException)` le laisse filer. Même règle pour les `catch` par élément des
  handlers appelés par un job.

## Commandes

```bash
dotnet build GameOn.sln
dotnet test GameOn.Application.Tests
dotnet run --project GameOn.Presentation --launch-profile Local      # http://localhost:5184/swagger
```

Pas de CI : compiler et tester avant de livrer. La suite doit rester entièrement verte.

## Versions et Git

- **Une version bouge à cinq endroits à la fois** : les six `.csproj` (`<Version>`), `OpenApiInfo.Version`
  dans `GameOn.Presentation/Program.cs`, le badge et le tableau « Versions » du README.
- **Paquets Microsoft, SDK et images Docker restent sur .NET 10** (pas de 11.x) et avancent ensemble : les
  références `10.0.x` des `.csproj`, `aspnet:10.0.x` et `sdk:10.0.x` du `Dockerfile` (épinglées au patch) ;
  `global.json` prend le SDK 10.0 le plus récent installé. `Microsoft.Bcl.Cryptography` est épinglé dans
  `GameOn.Presentation` tant qu'IdentityModel tire une version vulnérable.
- Messages de commit au format `type(scope): Phrase` (`feat(pokelol): …`, `fix(storage): …`, `chore: …`).
- **Toujours commiter au nom de l'utilisateur et ne jamais indiquer qu'une IA a participé** : aucun
  `Co-authored-by`, aucun trailer, aucune mention d'agent ou d'IA, ni dans un commit ni dans une PR.
- Ne commiter, pousser ou ouvrir une PR que sur demande. Jamais de réécriture d'historique sans accord.
- Ne jamais commiter de secret (chaîne de connexion, clé d'API, `launchSettings.json`). Les réponses brutes
  d'API contenant des PUUID ou Riot IDs du crew restent hors git (`scripts/fixtures/`).
