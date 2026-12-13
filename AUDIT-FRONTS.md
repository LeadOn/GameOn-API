# Audit de l'API : ce que les fronts devront suivre

Suivi des changements à reporter dans GameOn! Front, JungleDiff (et son appli desktop) et PeekDiff, au fil des
corrections de la branche `fix/api-audit`. **Obligatoire** : sans ça, quelque chose casse ou ment.
**Conseillé** : rien ne casse, mais le front gagnerait à suivre. Fichier de travail : à retirer (ou à garder
comme trace) au moment du merge.

**Vérifié le 2026-12-13 dans le code des trois fronts** (branches `main`) : aucun changement de l'API ne casse un front.
Il n'y a rien d'obligatoire. Le seul vrai défaut trouvé est la limite du pseudo du profil de GameOn! Front (100 au lieu de 50,
voir P1-6), et il existait déjà avant la branche (un 500 au lieu d'un 400 aujourd'hui).

**Fait le 2026-12-13** sur une branche `fix/api-audit` de chaque front : GameOn! Front `d54ba44`, JungleDiff `69b7bd2`, PeekDiff
`9f92b88`. Les points conseillés ci-dessous y sont traités ; les refus 400 de l'API (en anglais) sont traduits en
français par chaque front, une phrase inconnue n'est jamais affichée.

## P0-1 — Timeouts des jobs (`a28b255`)

Rien à faire côté fronts.

## P0-2 — Délai minimal des rafraîchissements anonymes (`7d62881`, `0b78766`)

L'API sert désormais les données stockées, sans appeler Riot ni HenrikDev, quand la même ressource a été
rafraîchie par un visiteur il y a moins de **2 min** (un compte) ou **5 min** (le crew). La réponse ne change pas
de forme (200 avec le compte, ou 204) : rien ne casse. Les admins (`gameon_admin`) ne sont pas freinés.

- **Conseillé — JungleDiff** `app/pages/summoner/[id].vue` (`handleRefresh`) : pendant le délai, le bouton
  « Rafraîchir » relit les mêmes données. Désactiver le bouton 2 min après un clic, ou afficher « Déjà à jour ».
- **Conseillé — PeekDiff** `app/pages/player/[id].vue` (`sync`) : idem.
- **Conseillé — PeekDiff** `app/pages/index.vue` (`syncCrew`) : le commentaire dit la route ouverte à tous ;
  ajouter qu'elle ne rappelle HenrikDev qu'une fois toutes les 5 min. Le bouton pourrait le dire aussi.
- À noter : l'API ne signale pas encore qu'un rafraîchissement a été sauté. Si un front veut l'afficher
  précisément, il faudra l'ajouter côté API (en-tête ou champ) — à décider.
- `GET lol/match/player/{id}` et `GET lol/match/last` bornent maintenant `page ≥ 1` et `size` à 1–50. JungleDiff
  demande 6 et 10 : rien à faire, sauf si un écran demande un jour plus de 50 games d'un coup.

## P0-3 — Identité des joueurs (`ba0b46e`)

Sur toute réponse contenant un `Player` ou un `PlayerDto`, `keycloakId` n'est écrit que pour un `gameon_admin`,
`fullName` que pour un utilisateur connecté. Pour les autres, **le champ est absent** (`undefined`), pas `null`.

- **Conseillé — PeekDiff** `app/utils/val-search.ts` : la recherche par vrai nom ne marche plus pour un visiteur
  anonyme (le champ est absent). Soit retirer `fullName` des noms candidats et du commentaire, soit garder (ça
  marche connecté).
- **Conseillé — types** : passer en optionnels les champs qui peuvent manquer.
  - PeekDiff `app/lib/types/player.ts` : `PlayerAccountDto.fullName: string | null` → `fullName?: string | null`.
  - JungleDiff `app/lib/types/home.ts` : `fullName: string | null` → `fullName?: string | null`.
  - JungleDiff `app/lib/types/admin.ts` : `LoLAdminAccountDto.keycloakId` → optionnel.
  - Les tests existants (`!!account.keycloakId`, `typeof name === 'string'`) gèrent déjà l'absence.
- **JungleDiff** `app/components/admin/AdminAccountModal.vue` : rien à faire. Le modal n'envoie `PATCH /Player`
  que si le compte a un `keycloakId` (`hasKeycloakUser`), donc jamais quand le champ est absent.
- **Conseillé — GameOn! Front** `admin-player-edit.component.ts` : si la page est chargée avec un jeton que Keycloak n'a
  pas pu renouveler, l'API répond en anonyme et le formulaire arrive sans `keycloakId` ni nom complet. Le nom complet
  étant obligatoire, l'enregistrement est bloqué ; si l'admin le retape, il enverrait `keycloakId: null` et détacherait
  le compte (le jeton toujours périmé ferait alors répondre 401, d'où un risque très faible). Garde-fou : refuser
  d'enregistrer quand le joueur chargé n'a pas de champ `keycloakId` (`!('keycloakId' in player)`).
- GameOn! Front (intercepteur Keycloak) et les BFF de JungleDiff et PeekDiff envoient le token : les pages
  admin et « mon compte » voient toujours les deux champs.

## P0-4 — Échec d'authentification (`35c971d`)

Un token invalide ou expiré ne fait plus répondre 401 sur une route publique : la requête passe en anonyme et
renvoie les données publiques. Une route `[Authorize]` répond toujours 401, mais **sans corps JSON**
(`{ error: "Unable to authenticate…" }` a disparu ; la cause est dans l'en-tête `WWW-Authenticate`).

- Rien à faire : les fronts ne lisent que le statut (`code === 401` → « Session expirée » dans
  `lol-admin.ts` et `val-admin.ts`).
- **Appli desktop JungleDiff** : rien à faire. Elle ne parle qu'au client League ; ses envois passent par le site
  (`useDesktopClient.ts`), dont le serveur joint le jeton, et un 401 y est déjà traité comme « à retenter ».

## P0-5 — Remplacement atomique des games (`1592943`)

Rien à faire côté fronts : une resynchro ou un import de custom qui échoue laisse désormais la copie stockée
intacte au lieu d'une game vide (l'appli desktop JungleDiff qui retente une custom ne l'efface plus à chaque essai).

## P1-1 — Historique de rang Flex

`GET lol/Summoner/{id}/rank` **sans** `granularity` garde maintenant un point par game en Flex comme en Solo (les
séries de victoires ou de défaites n'étaient plus qu'un seul point). Rien à faire : aucun front n'appelle cette
route sans `granularity` (JungleDiff envoie toujours `Day` ou `Month`, chemin non touché).

## P1-4 — `ValGame.IsCompleted`

Un match Valorant que HenrikDev déclare inachevé est désormais stocké `isCompleted: false` (il l'était à `true`).
Rien à faire : PeekDiff déclare le champ (`types/match.ts`) sans le lire. Les matchs déjà en base gardent leur
valeur ; une réimportation admin les corrige.

## P1-6 — Textes trop longs : 400 au lieu de 500 (`29f974b`, `93fa991`)

Une saisie trop longue (ou un pseudo / nom vide) répond maintenant **400** avec le champ en cause
(`"nickname is longer than 50 characters."`), rien n'est enregistré. Rien ne casse : ces cas répondaient 500.
Les claims Keycloak à la première connexion et la charge de l'appli desktop (customs) sont coupés, sans erreur.

Longueurs : pseudo 50, nom complet 100, Riot ID 150 + tag **10**, highlight nom 50 / description 500 / lien
3000, plateforme 50, tournoi nom 100 / description et règles 5000 / URLs 3000.

- **GameOn-Front**
  - **Conseillé — profil** (`profile.component.ts` et `.html`) : le pseudo accepte 100 caractères, l'API 50. Passer
    `Validators.maxLength` et `maxlength` du pseudo à 50, et afficher le message d'un 400.
  - Highlight, admin joueur, admin plateformes, tournois : les limites du formulaire sont déjà dans celles de l'API
    (lien de highlight 300, sous les 3000). Rien à faire.
- **JungleDiff**
  - `PATCH /player/me` et `PATCH /player` (`GameOnClient.ts`) : afficher le message d'un 400.
  - `AdminAccountModal.vue` (`PATCH lol/Summoner/{id}/admin`) : tag limité à 10 caractères, 400 sinon.
  - `POST lol/match/{matchId}/import` : un ID mal formé (autre chose que `EUW1_123…`) répond 400 au lieu
    d'être enregistré. L'appli desktop envoie
    `{platformId}_{gameId}` (`EUW1_…`), qui passe ; un refus 4xx est abandonné, pas retenté en boucle.
- **PeekDiff**
  - `PATCH /player/me` : afficher le message d'un 400.
  - `PATCH val/player/{id}/admin` : tag limité à 10 caractères, 400 sinon.

## P1-7 — Rafraîchissement du crew

Rien à faire : un compte en échec ne bloque plus les suivants (LoL et Valorant). Le bouton « rafraîchir le crew »
(`PATCH lol/Summoner/ranks`) ne répond plus 500 pour un seul compte cassé.

## P2-2 — Réponses « introuvable »

- Rien à faire : `GET lol/Match/{id}` et `GET fifa/Tournament/{id}` gardent leur 204 pour « inconnu »
  (`DesktopClientPanels.vue` et la page tournoi de GameOn-Front en dépendent) ; Swagger le dit désormais.
- `PATCH lol/Summoner/{id}` sur un joueur inconnu répond 404 au lieu de 500.
- `GET /Player/me` répond 401 quand le jeton n'identifie aucun joueur (au lieu d'un 204 vide).
- Plus tard, si on veut des 404 : adapter d'abord `DesktopClientPanels.vue` (404 ⇒ « missing ») et
  `tournaments-details.component.ts`, puis l'API.

## P2-3 — Filtre `queues`

Rien à faire : `?queues=abc` sur `lol/Match/player/{id}`, `lol/Match/last` et `lol/Summoner/{id}` répond 400 au lieu
de 500. Les fronts n'envoient que des IDs numériques.

## P2-4 — Annulation des lectures

Rien à faire : les routes `GET` s'arrêtent quand le client abandonne la requête (paramètre invisible dans Swagger).
Les écritures vont toujours au bout.

## P2-5 — `PlayerDto.CreatedOn`

Rien à faire : le défaut passe en UTC, et toutes les réponses recopient déjà la date du joueur.

## P2-6 — Hasard PokeLoL

Rien à faire : seule la règle d'AGENTS.md change (Hash01 pour les tirages de game, `ctx.Rng` pour les actions
ponctuelles enregistrées sous verrou). Le code ne change pas.

## P2-7 — Stockage des images

Rien à faire : une image absente reste « introuvable » ; une panne de MinIO répond désormais 500 (logué) au lieu
de passer pour une image manquante. L'envoi d'une photo ou d'un logo en échec répond toujours 500.

## P2-9 — Fournisseur du coach

Rien à faire côté fronts. Côté prod : vérifier que `LLM_PROVIDER` est défini (sinon l'API passe sur Groq et
attend `GROQ_API_KEY`) ; une valeur inconnue empêche désormais le démarrage.

## P3-1 — Clients HTTP

Rien à faire : changement interne (connexions réutilisées vers Riot, Data Dragon, OP.GG…).

## P3-2 — Limiteur HenrikDev

Rien à faire : interne. Une rafale d'appels Valorant attend sa place au lieu de dépasser le quota (moins de 500
dus à un 429 de HenrikDev).

## P3-3 — Limites Riot

Rien à faire : un 429 de Riot avec une courte attente est rejoué une fois côté API ; au-delà, l'hôte est laissé
tranquille le temps demandé et la réponse reste une erreur comme avant.

## P3-4 — Cache des parties en cours

Rien à faire : `GET lol/live` répond tout de suite avec les réponses connues quand un rafraîchissement est déjà en
cours (au plus une minute et un rafraîchissement de retard).

## P3-11 — Taille des images envoyées

Une image de plus de 5 Mo répond **413** (message « The picture is larger than 5 MB. ») au lieu d'être stockée.

- **GameOn-Front** : `profile.component.ts` (photo de profil) et l'admin des tournois (logo) : refuser au-delà de
  5 Mo avant l'envoi, et afficher le 413.
- **JungleDiff** : `GameOnClient.uploadProfilePicture` : même contrôle avant l'envoi, message clair sur un 413.
- PeekDiff : rien à faire (pas d'envoi d'image).

## NU1903 — Paquets et images

Rien à faire côté fronts. Côté prod : reconstruire l'image (runtime `aspnet:10.0.16`, qui corrige le déni de
service CVE-2026-128145).

## Stats Valorant — KAST et aces

Rien à faire côté fronts. Le KAST de PeekDiff peut baisser légèrement et le nombre d'aces monter, mais seulement pour
les parties recalculées après le déploiement : les stats déjà stockées ne changent pas.
