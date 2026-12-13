# CLAUDE.md

> Ce fichier est chargé **à chaque session**. Il reste court volontairement.
> Le détail vit dans `.claude/rules/` (référence) et `.claude/skills/` (procédures chargées à la demande).

## Projet

- **Nom** : `Drangit`
- **Contexte métier** : site vitrine listant les dépôts publics de <https://github.com/drangoht>.
  Les données viennent de l'API GitHub au runtime, complétées par un fichier éditorial
  versionné. Bilingue FR/EN, déployé en conteneur Docker.
- **Solution** : `src/Drangit.slnx`
- **Cible** : .NET `10.0`

## Commandes

```bash
dotnet build src/Drangit.slnx -warnaserror
dotnet test  --solution src/Drangit.slnx
dotnet format src/Drangit.slnx --verify-no-changes               # avant tout commit

# Boucle rapide : tout sauf les tests d'intégration
dotnet test --solution src/Drangit.slnx -- --filter-not-trait "Category=Integration"

# Calculs du script du prompt (ADR 0014) ; ses parcours Chrome sont dans dotnet test
node --test tests/console/console-core.test.js

# Exécution locale — aucun secret n'est requis (ADR 0003) : sans jeton, l'API GitHub
# anonyme accorde 60 requêtes par heure, très au-delà de ce que le cache consomme.
cd src/Drangit.Web
dotnet user-secrets set "GitHub:Token" "<jeton>"   # facultatif, pour lever le quota
dotnet run

# Conteneur
docker build -t drangit:local .
docker compose up -d          # lit .env (voir .env.example)
```

## Repères dans le code

| Où | Quoi |
|---|---|
| `Repositories/` | modèle (`Repository`, `RepositorySlug`, `LocalizedText`), port `IRepositoryCatalog`, filtres |
| `Repositories/GitHub/` | **seul** endroit qui parle le vocabulaire GitHub — couche anti-corruption |
| `Repositories/Editorial/` | fusion avec `data/repositories.json` (sujets, descriptions, captures, traductions, dépôts masqués) |
| `Repositories/Snapshots/` | instantané de repli quand l'API est indisponible |
| `Localization/` | préfixe de langue du chemin (`CulturePath`, `CulturePrefix`) — ADR 0006 |
| `Resources/SharedResources*.resx` | traductions FR/EN — les deux fichiers portent les mêmes clés |
| `docs/adr/` | décisions structurantes, dont la dérogation mono-projet (ADR 0002) |

## Règles non négociables

1. **Aucun code de production sans test rouge préalable.** Cycle red → green → refactor.
2. **YAGNI > SOLID > patterns.** On n'abstrait pas sur une hypothèse. Règle de trois : la 1re occurrence on écrit, la 2e on duplique, la 3e on factorise.
3. **Ne jamais nommer un design pattern comme justification.** On décrit le problème, on cherche l'idiome .NET natif, on ne sort le pattern GoF qu'après. → skill `choix-pattern`.
4. **La règle de dépendance est absolue.** Le modèle du dossier `Repositories/` ne connaît ni HTTP, ni disque, ni ASP.NET. Une infraction = un test d'architecture qui casse, pas une discussion.
5. **Une interface appartient à son consommateur**, pas à son implémentation (DIP au sens de Robert C. Martin).
6. **Nullable + warnings-as-errors + analyzers.** Un warning est une erreur. Pas de `!` sans commentaire justifiant l'invariant.
7. **`CancellationToken` propagé partout.** Pas de `.Result`, pas de `.Wait()`, pas de `async void`.
8. **Refactoring et changement fonctionnel = deux commits.** Jamais mélangés.
9. **Ne pas exposer une entité de domaine dans un contrat public** (API, message, DTO de sortie).
10. **Si une règle ci-dessus doit être violée, l'écrire dans un ADR** (`docs/adr/`, skill `adr`), pas dans un commentaire.

## Spécifique à ce projet

- **Aucune donnée de compte ne sort du dossier `Repositories/GitHub/`.** `permissions`, `owner`,
  `private`, `visibility` ne franchissent pas la couche anti-corruption ; `private` et
  `visibility` n'y vivent que le temps de **refuser** un dépôt.
  `tests/…/Architecture/DonneesPriveesTests.cs` le vérifie — ne pas le contourner.
- **Le jeton d'API est facultatif** (ADR 0003). Le site doit continuer de fonctionner sans lui :
  ne jamais introduire de code qui l'exige. Un jeton vide n'est **pas** un jeton — il produirait
  un en-tête `Bearer ` vide, que GitHub refuse par un 401.
- **Un quota épuisé n'est pas une panne.** Il a son propre type (`GitHubRateLimitException`) et
  son propre message de journal, qui porte l'heure de réarmement.
- **Refit : `AliasAs` pour renommer un paramètre, jamais `Query`.** Avec `Query`, le générateur
  émet `perPage` au lieu de `per_page` : GitHub l'ignore, la page retombe à 30, et la pagination
  s'arrête en croyant avoir vu une page incomplète — sans aucune erreur.
- **La carte de GitHub n'est affichée nulle part** (ADR 0009). Elle réécrit en anglais ce que
  la page dit déjà, impose son fond clair et l'avatar du compte, et coûte une requête vers un
  tiers. `og:image` prend la capture du fichier éditorial, ou à défaut `wwwroot/og-share.png`
  (`SeoHead.ShareImageUrl`).
- **Toutes les pages sont dans la fenêtre de terminal** (ADR-0015) : chacune montre la sortie
  de la commande qui l'aurait produite — la fiche est `man <dépôt>` (section 7, en-tête et
  pied par `Terminal.ManualHeaderOf` / `ManualFooterOf`), « À propos » est `finger`, une
  adresse inconnue un `cd` vers un dossier absent, un dépôt inconnu un `man` sans page (rendu
  par `NotFound.razor`, que le middleware rejoue sur le 404 de la fiche), une erreur une
  erreur de segmentation. Une nouvelle page s'écrit dans `TerminalWindow`, avec l'écho
  (`PromptText`) et le `PromptForm` final, qui envoie la commande à l'accueil. Pas de
  vignette dessinée : les captures du fichier éditorial ont leur section, avec un `onerror`
  qui retire l'image qui n'a pas répondu.
- **La teinte d'un langage** (`RepositoryVisual.InkOf`) colore son nom dans `ls -l`. Les
  couleurs de `linguist` sont faites pour un fond clair, et les plus sombres (PowerShell, Lua,
  Ruby) disparaissent sur le terminal : sous un seuil de luminance, `InkOf` les éclaircit.
  **Ajouter un langage à la table demande de regarder le résultat**, pas seulement de lire la
  valeur.
- **Toute chaîne affichée passe par `IStringLocalizer<SharedResources>`.** Un texte en dur
  dans un composant casse la moitié du site.
- **Ajouter une clé de traduction, c'est l'ajouter dans les deux `.resx`.**
- **La langue est portée par le chemin** (`/en/…`, `/fr/…`, ADR 0006), détachée en
  `PathBase` à l'entrée du pipeline : aucune route `@page` ne la connaît. Conséquence à ne
  pas perdre de vue — **tout lien interne doit être relatif** (`href="repos/x"`), car
  `<base href>` porte le préfixe. Un `href="/repos/x"` absolu échappe à la base et renvoie
  le visiteur en anglais. Seuls les liens du sélecteur de langue sont absolus, à dessein.
- **Ajouter une page indexable, c'est l'ajouter au plan du site** (`Seo/Sitemap.cs`, une
  entrée par langue) **et lui donner un `SeoHead`**, qui pose sa canonique et ses `hreflang`
  réciproques. Une réciprocité manquante fait ignorer tout le groupe, sans rien signaler.
- **Le contenu éditorial s'applique en sortie du catalogue**, après le cache et après le repli
  sur instantané : une correction prend effet même quand GitHub est injoignable. Ne pas
  l'appliquer avant la mise en cache.
- Le rendu est **Blazor SSR statique** : aucun composant interactif, aucun circuit, les
  formulaires sont de vrais `<form>` HTML (GET pour les filtres). Seule exception, écrite dans
  l'ADR 0008 : un script de `wwwroot/` peut **enrichir** ce qui fonctionne déjà sans lui.
  Le critère n'est pas la quantité de JavaScript, c'est ce qui disparaît quand il est absent —
  si c'est une fonction du site, le script est au mauvais endroit. Il ne connaît donc aucune
  règle métier : il présente et il navigue.
- **L'accueil est une fenêtre de terminal, et rien d'autre** (ADR 0010) : pas de barre de
  critères, pas de sélecteur de langage, pas de vitrine. Tout passe par le prompt. Le dépôt que
  le fichier éditorial désigne ouvre la liste au lieu d'avoir son bloc.
- **Une commande d'information doit répondre sans JavaScript.** `topics` et `langs` sont le seul
  endroit où l'on découvre les sujets et les langages : le serveur les rend lui-même
  (`KnownOutputs` dans `Home.razor`), en plus du script qui les affiche sans recharger. Une
  sortie ajoutée au balisage sans être ajoutée à cette liste ne répondra qu'avec JavaScript.
- **Le prompt a deux moitiés, et une seule connaît le vocabulaire.** `RepositoryCommand.Parse`
  (serveur, testé) traduit une ligne en filtre, en fiche, en page ou en dossier — et un premier
  mot inconnu en `command not found`, rendu sur place avec la recherche suggérée (ADR 0013) ; `wwwroot/console.js`
  n'intercepte **que** les commandes dont la page contient déjà la sortie, et laisse partir
  tout le reste. **Ajouter une commande d'information, c'est ajouter un `<div data-output="…">`
  dans `Home.razor`** — le script n'a pas à le savoir, et le texte reste dans les `.resx`.
  Ajouter une commande qui filtre ou qui navigue, c'est un cas dans le parseur, avec son test.
- **Une sortie se résout par la ligne entière, puis par son premier mot**, côté serveur
  (`OutputFor` dans `Home.razor`) comme côté script (`nameOf`) : `apt moo` a son propre bloc,
  `uname -a` répond par celui d'`uname`. Les messages du shell que le script complète
  (`event not found`, `reverse-i-search`) sont des `<span data-message="…">` rendus par le
  serveur : le script n'écrit aucun texte.
- **Une commande qui filtre ne recharge plus la page** (ADR 0011) : le script va chercher la
  sortie au serveur et l'empile, comme un terminal. Il n'extrait que `.cli__screenful` — jamais
  `.cli__intro`, sans quoi la bannière se répéterait à chaque commande — et rend la main au
  navigateur dès que la réponse n'en contient pas, ce qui est le cas de `open`.
- **Les tubes ne portent que sur la liste des dépôts** (ADR-0017) : le parseur traduit
  `| grep MOT` en terme de recherche et `| sort [-r]`, `| head -n N`, `| wc -l` en
  `ListingPipe`, porté par l'adresse (`sort=name|name-r`, `head=N`, `wc=l`). Le script n'en
  sait rien : la ligne part au serveur comme toute commande de filtre. Les étages s'appliquent
  dans un ordre canonique (grep, sort, head, wc) ; une forme non prise en charge répond
  `UnsupportedPipe`, une commande inconnue après `|` est introuvable.
- **Un pagineur ne change pas la sortie** : `cmd | less`, `cmd | more` se lisent comme `cmd`,
  `less FICHIER` comme `cat FICHIER` — côté serveur (`Terminal.UnpagedOf`) comme côté script
  (`pagerOf`, qui découpe en plus la sortie en écrans). `exit` ne rend pas le formulaire : la
  session est close, un lien relatif la rouvre. Dans un dossier, l'onglet porte le titre de
  la fenêtre ; à l'accueil, le nom du site, pour les moteurs de recherche.
- **`man <page>` et `<commande> --help` sont des sorties comme les autres**, générées par
  `ManualTopics` / `UsageTopics` dans `Home.razor` (texte dans les `.resx` : `Man.<page>`,
  `Usage.<commande>`, l'en-tête de `man` par `Terminal.ManualPageOf`). Documenter une nouvelle
  commande, c'est ajouter son nom à ces listes et ses deux textes dans les deux `.resx`. Un
  `man` qu'aucune page ne couvre arrive au parseur (`MissingManual`) et répond comme man-db.
- **`cd <dépôt>` entre dans un dossier virtuel** (ADR 0012) : `?cwd=<slug>` sur l'accueil,
  renvoyé par un champ caché du formulaire. Un nom qui ne désigne aucun dépôt, inconnu ou
  ambigu, répond `No such file or directory` avec la recherche suggérée (`NoSuchDirectory`,
  ADR-0016). Le dossier montre ce que le catalogue sait (`RepositoryDirectory`) : en entrant,
  `ls` ; `ls -a`, `ls -l`, `ls -la` sont des sorties (`LsVariants`). **Une seule requête
  GitHub de plus, et seulement dans un dossier** : le dernier commit, pour `git log -1`
  (`IRepositoryCatalog.GetHistoryAsync`, mis en cache comme le catalogue ; un échec répond
  sans historique et n'empêche pas la page). Du commit, seuls l'empreinte, le nom de l'auteur,
  la date et le message sortent de `Repositories/GitHub/` — jamais l'adresse ni le compte.
  Les sorties du dossier dépendent du dépôt : après un `cd` chargé par le script, `moveTo`
  reprend l'invite, le titre, le champ caché et les sorties de la page rapportée.
- **Le script du prompt est sous tests** (ADR 0014). Les calculs (`!!`, complétion, colonnes,
  résolution d'une sortie) vivent dans `wwwroot/console-core.js`, sans DOM, testés par
  `node --test tests/console/console-core.test.js`. Les gestes sont des parcours Playwright
  dans `tests/…/Browser/` (`Category=Browser`), sur le Chrome installé — dont celui qui garde
  qu'une commande de filtre **n'est pas** interceptée. Un nouveau calcul va dans
  `console-core.js` avec son test Node ; un nouveau geste, dans un parcours. Sans Chrome sur
  le poste : `--filter-not-trait Category=Browser`. Le `Dockerfile` les écarte aussi (pas de
  Chrome dans l'image du SDK) ; le workflow construit l'image dès la pull request, pour qu'un
  Dockerfile cassé se voie avant la fusion et non sur `main`, sans déploiement.

## Réflexes attendus

| Situation | Faire |
|---|---|
| Je vais créer une interface / une abstraction | skill `choix-pattern` |
| Je vais implémenter un comportement | skill `tdd` |
| Je viens de modifier du code | skill `revue-clean-code` |
| Le code sent mauvais mais marche | skill `refactoring` |
| Choix structurant / arbitrage | skill `adr` |
| Feature complète | skill `nouvelle-feature` |

## Attitude

- Si une demande est ambiguë ou si l'exigence sent le sur-design, **le dire avant d'écrire du code**.
- Proposer la solution la plus simple qui passe les tests, puis mentionner l'évolution possible — sans l'implémenter.
- Pas de commentaire qui paraphrase le code. Le commentaire explique le **pourquoi**, jamais le **quoi**.
- Ne jamais désactiver un test ou un analyzer pour faire passer la CI.

## Référence détaillée (à charger si besoin)

@.claude/rules/00-principes.md

Les autres fichiers de `.claude/rules/` ne sont **pas** importés automatiquement (coût de contexte).
Les lire à la demande : `10-solid.md`, `20-clean-code.md`, `30-design-patterns.md`,
`40-architecture.md`, `50-tests.md`, `60-csharp.md`, `70-async-perf.md`.
