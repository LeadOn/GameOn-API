# Changelog joueurs dans JungleDiff

Tu travailles sur **JungleDiff** (`junglediff.fr`), le front League of Legends de GameOn! (stats, records,
coach IA, PokeLoL…). Il consomme l'API GameOn! (`https://gameon-api.valentinvirot.fr`, routes `lol/...`).

Clé `localStorage` : `junglediff`.

**L'appli desktop JungleDiff** a son propre cycle de version. Si son code est dans ce dépôt, donne-lui son
propre changelog avec le même mécanisme : un dossier de fragments, un `changelog.json` et un `CHANGELOG.md`
à elle, sa propre version, la clé `junglediff-desktop`, et la modale affichée dans l'appli (le stockage
qu'elle utilise déjà si le `localStorage` ne convient pas). Mutualise le code (script, logique, composants),
pas les fichiers de changelog. Si elle est dans un autre dépôt, ne t'en occupe pas et dis-le-moi.

Beaucoup de nouveautés de JungleDiff viennent de l'API (règles PokeLoL, coach, imports du client). Elles
s'écrivent ici, en fragments de ce front.

## Ce que je veux

Un changelog **destiné aux joueurs**, écrit au fil des PR, livré avec le front et affiché dans une modale
« Quoi de neuf » au premier chargement d'une nouvelle version. **Aucun back-end** : pas d'appel à l'API GameOn!,
pas de base. Le changelog fait partie du bundle déployé ; il ne peut donc jamais annoncer une version qui
n'est pas en ligne.

Avant de coder, lis les instructions du dépôt (`AGENTS.md`, `CLAUDE.md`, README…), repère la stack (framework,
bundler, gestionnaire de paquets, tests, lint), **comment la version de l'appli est définie et injectée au
build** (`package.json`, tag git, variable d'environnement…) et comment une release est faite aujourd'hui.
Adapte tout ce qui suit à ces conventions plutôt que d'en importer d'autres. Si quelque chose bloque vraiment
(pas de version exploitable, par exemple), demande-moi avant de l'inventer.

### 1. Les fragments : un fichier par changement visible

Chaque PR qui change quelque chose pour les joueurs ajoute un fichier dans `.changes/` (nom libre en
kebab-case, par exemple `.changes/filtre-par-saison.md`) :

```markdown
---
kind: feature
scope: stats
---
Les statistiques se filtrent maintenant par saison.
```

- `kind` (obligatoire) : `feature` (nouveauté), `improvement` (amélioration) ou `fix` (correction).
- `scope` (facultatif) : slug minuscule (`a-z`, `0-9`, tirets, 40 caractères au plus) qui dit la zone du
  produit touchée.
- Le corps : **en français, écrit pour un joueur** (pas pour un dev : ni nom de composant, ni « refacto »),
  Markdown simple, une à trois phrases, 1 000 caractères au plus.
- Une PR peut ajouter plusieurs fragments, ou aucun si rien ne change pour les joueurs.
- Ajoute un `.changes/README.md` court qui explique ce format.

Pourquoi des fragments plutôt qu'un `CHANGELOG.md` modifié dans chaque PR : pas de conflit de merge, et le
texte est écrit au moment où on sait ce qu'on livre.

### 2. Le script `changelog` (sans dépendance, dans le langage outillage du dépôt, Node en général)

Trois commandes, branchées dans les scripts du projet (`npm run changelog:…` ou équivalent) :

- **`check`** : valide tous les fragments (en-tête présent, `kind` connu, `scope` conforme, texte non vide
  et borné) et sort en erreur avec un message clair sinon. Avec `--base <ref>`, vérifie aussi que la branche
  ajoute au moins un fragment par rapport à `<ref>` (contournable par `--allow-empty` pour une PR sans
  impact joueur).
- **`release <version>`** (par défaut la version du projet) :
  1. refuse une version qui n'est pas du semver, ou déjà présente dans `changelog.json` ;
  2. refuse s'il n'y a aucun fragment (sauf `--allow-empty`) et lance `check` ;
  3. ajoute la release **en tête** de `changelog.json` :
     `{ "version": "1.4.0", "date": "<ISO 8601 UTC>", "title": null, "entries": [{ "kind", "scope", "text" }] }`,
     les entrées triées `feature`, puis `improvement`, puis `fix` (ordre des fichiers ensuite) ;
     `--title "…"` remplit `title` ;
  4. ajoute la même release en tête de `CHANGELOG.md` (titre `## 1.4.0 — 2026-12-12`, sous-sections
     « Nouveautés », « Améliorations », « Corrections ») ;
  5. supprime les fragments consommés.
  Branche-le dans le processus de release existant (juste après le bump de version, avant le commit et le
  tag), sans casser ce qui existe.
- **`notes <version>`** : écrit sur la sortie standard la section Markdown de cette version, pour pouvoir
  créer la release GitHub avec `gh release create v<version> --notes-file -` si le dépôt a une CI de
  déploiement (à ajouter seulement s'il y en a une ; sinon, documente la commande).

`changelog.json` et `CHANGELOG.md` sont commités. Démarre `changelog.json` vide (`[]`) : on ne reprend pas
d'historique.

### 3. Dans l'appli

- **Importe `changelog.json` statiquement** (il doit être dans le bundle, pas servi depuis `public/` où un
  cache le désynchroniserait du code). Type-le si le projet est en TypeScript.
- **Version courante** : celle déjà injectée au build ; sinon, injecte celle du `package.json`.
- **« Quoi de neuf »** : au chargement, lis `localStorage['<clé>.changelog.lastSeenVersion']` (clé donnée
  plus bas).
  - absente (premier passage, ou premier déploiement de cette fonctionnalité) : montre **la dernière release
    seule** ;
  - plus ancienne que la version courante : montre les releases strictement plus récentes que celle-ci et
    au plus égales à la version courante, **5 au plus**, la plus récente en premier ;
  - sinon, rien.
  À la fermeture (bouton, Échap, clic dehors), enregistre la version courante. Aucune modale si
  `changelog.json` est vide. Comparaison semver correcte (`1.10.0` > `1.9.0`, une pré-release avant sa
  version finale), sans dépendance si possible.
  Mets cette logique (choix des releases à montrer, comparaison semver) dans un module pur, **testé** si le
  dépôt a des tests.
- **Page « Changelog »** (route `/changelog`, ou ce qui colle aux routes existantes) : tout l'historique,
  une carte par release (version, date en `fr-FR`, titre), entrées groupées « Nouveautés / Améliorations /
  Corrections », `scope` en pastille. Le texte est du Markdown : rends-le avec ce que le projet utilise déjà,
  assaini.
- **Accès** : un lien vers cette page dans le menu ou le pied de page, avec une pastille tant que la version
  courante n'a pas été vue.
- Respecte le design system du front (composants, thème clair/sombre, responsive) et l'accessibilité de la
  modale (focus piégé puis rendu, `aria-modal`, titre lié, Échap).
- Libellés en français.

### 4. Le processus

- Ajoute au modèle de PR (crée-le s'il n'existe pas) une case « fragment `.changes/` ajouté, ou aucun impact
  joueur ».
- Documente la règle dans les instructions du dépôt (`AGENTS.md` / `CLAUDE.md` / README) : toute PR visible
  pour les joueurs ajoute un fragment ; **un changement fait côté API que les joueurs remarquent s'écrit dans
  le front qui l'expose**, puisque l'API n'a plus de changelog.

### 5. Fini quand

- `check`, `release` et `notes` marchent (essaie `release` sur une copie ou une branche jetable, puis
  remets les fichiers en état) ;
- la modale et la page s'affichent, testées avec une release d'exemple (retirée ensuite de `changelog.json`) ;
- build, lint et tests du dépôt verts ;
- un fragment décrivant cette fonctionnalité est ajouté, pour qu'elle soit annoncée à la prochaine release.

Ne commite pas, ne pousse pas et n'ouvre pas de PR sans que je le demande. Aucune mention d'IA ni de
co-auteur dans les commits ou les PR.
