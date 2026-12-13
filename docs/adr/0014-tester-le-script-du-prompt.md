# ADR-0014 — Mettre le script du prompt sous tests

- **Statut** : Accepté — révise la conséquence « non testé » de l'ADR 0008
- **Date** : 2026-12-13
- **Décideurs** : drangoht

## Contexte

L'ADR 0008 a accepté un script client sans tests : environ 150 lignes qui empilaient des
sorties, rappelaient l'historique et complétaient au Tab. La conséquence était écrite : une
régression ne serait vue qu'à l'œil. Le coût d'un navigateur en CI paraissait sans rapport
avec un confort de saisie.

Le script fait aujourd'hui 850 lignes. S'y sont ajoutés l'empilement des sorties rapportées
du serveur (ADR 0011), le changement de dossier (ADR 0012), la recherche Ctrl+R, l'expansion
`!!`, la complétion mot par mot, le curseur en bloc et le défilement. Chaque lot s'est vérifié
à la main dans un navigateur, en rejouant les mêmes gestes ; le plus important d'entre eux —
qu'une commande de filtre **ne soit pas** interceptée — n'est gardé par rien.

Deux natures de code s'y mêlent : des **calculs** (développer `!-2`, trouver le début commun
de propositions, les ranger en colonnes, dire quelle sortie désigne une ligne) et du
**câblage** (touches, `fetch`, DOM, historique du navigateur).

## Options envisagées

### A — Statu quo : vérifier à l'œil

**Avantages** — aucun outillage. **Inconvénients** — le risque grandit avec chaque lot, et
le geste le plus important n'est vérifié que si l'on y pense.

### B — Tests unitaires des calculs, avec le lanceur de tests de Node

Les calculs sortent dans `console-core.js`, un fichier sans DOM chargé avant le script, et
`node --test` les exerce.

**Avantages** — aucune dépendance npm, aucun `package.json` ; millisecondes ; Node est déjà
sur la machine de CI. **Inconvénients** — ne couvre pas le câblage, qui est l'essentiel du
risque.

### C — Parcours dans un vrai navigateur, depuis la suite xUnit

Playwright pour .NET pilote le Chrome installé sur la machine (`Channel = "chrome"`) contre
le site démarré sur un vrai port par `WebApplicationFactory.UseKestrel()` (.NET 10), avec la
même doublure de GitHub que les tests d'intégration.

**Avantages** — couvre ce que voit le visiteur ; un seul langage de test et un seul
`dotnet test` ; aucun navigateur à télécharger, Chrome étant présent sur les machines Ubuntu
de GitHub. **Inconvénients** — un paquet NuGet de plus et son pilote ; quelques secondes par
parcours ; la suite exige Chrome sur le poste.

### D — Une suite Playwright en TypeScript

**Inconvénients** — un second écosystème (npm, `package.json`, lanceur) dans un projet .NET
pour quelques parcours : écartée.

## Décision

Nous retenons **B et C ensemble**, chacune pour ce qu'elle couvre bien :

- les **calculs** sortent du script dans `wwwroot/console-core.js` et sont testés par
  `node --test` (`tests/console/`) ; ils ne touchent ni au DOM ni au réseau ;
- les **gestes** sont des parcours Playwright dans `tests/Drangit.Tests/Browser/`, marqués
  `Category=Browser` ; ils sont peu nombreux et portent sur ce qui casserait sans bruit :
  une commande locale répond sans requête, une commande de filtre **part** au serveur et
  s'empile, `cd` change l'invite, un mot inconnu ne touche pas l'adresse, Tab complète,
  Ctrl+L efface.

Le script reste sans règle métier (ADR 0008) : la sortir ne fait que déplacer des calculs de
présentation.

## Conséquences

**Positives** — le geste le plus important est gardé ; une régression du script casse la CI
au lieu d'attendre un œil ; la vérification à la main n'est plus obligatoire à chaque retouche,
seulement pour ce que les parcours ne couvrent pas (le rendu).

**Négatives** — un fichier JavaScript de plus servi au navigateur ; une dépendance NuGet
(`Microsoft.Playwright`) ; la suite complète exige Chrome. Sur un poste sans Chrome, les
parcours échouent : `--filter-not-trait Category=Browser` les écarte.

**À surveiller** — la durée de la suite. Au-delà d'une dizaine de parcours, il faudra
regrouper.

## Suivi

- [x] `console-core.js` et ses tests Node.
- [x] Parcours Playwright dans la suite xUnit.
- [x] Étape `node --test` dans la CI.
- [x] `CLAUDE.md` : la règle « `console.js` n'est couvert par aucun test » est remplacée.
