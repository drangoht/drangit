# ADR-0016 — Rendre le dossier d'un dépôt plus réaliste, dernier commit compris

- **Statut** : Accepté
- **Date** : 2026-12-13
- **Décideurs** : drangoht
- **Déroge à** : ADR-0012, sur un point (une requête GitHub par dossier ouvert)

## Contexte

`cd <dépôt>` entre dans un dossier virtuel (ADR 0012). Trois choses y trahissent encore le
site :

1. **`cd` vers un nom inconnu cherche** au lieu d'échouer : `cd emacs` liste les dépôts qui
   contiennent « emacs », là où bash répond `No such file or directory`. Depuis l'ADR 0013, un
   verbe inconnu échoue avec sa piste de recherche ; `cd` est le dernier à chercher en silence.
2. **`ls` répond toujours `ls -la`** : les fichiers cachés, les droits, les tailles, même quand
   on n'a demandé que les noms.
3. **Un dossier git sans historique.** `git log -1` est le premier réflexe dans un clone, et
   le catalogue n'a rien pour y répondre : il connaît la date du dernier push, pas le commit.

L'ADR 0012 a posé que le dossier ne montre que ce que le catalogue sait, **sans aucune requête
GitHub de plus**. Le dernier commit oblige à revenir sur ce point.

## Options envisagées (pour `git log -1`)

### A — Ne pas l'offrir

**Avantages** — l'ADR 0012 tient tel quel.
**Inconvénients** — la commande la plus attendue dans un clone répond `command not found`.

### B — Le fabriquer à partir du catalogue

Auteur et date du dernier push, sans empreinte ni message.
**Inconvénients** — une sortie que git n'écrit jamais ; ou bien une empreinte inventée, ce que
le site s'interdit (« rien de ce qui est montré n'est inventé », ADR 0012).

### C — Le demander à GitHub, une fois par dépôt et par durée de cache

`GET /repos/{compte}/{dépôt}/commits?per_page=1`, à l'ouverture d'un dossier, mis en cache aussi
longtemps que le catalogue.

**Avantages** — la vraie empreinte, le vrai message, la vraie date.
**Inconvénients** — une requête de plus par dossier ouvert ; sans jeton, le quota anonyme est de
60 requêtes par heure, partagé avec le catalogue.

## Décision

Nous retenons **l'option C**, avec ces garde-fous :

- la requête ne part **qu'à l'ouverture d'un dossier**, jamais pour la liste ;
- la réponse est **mise en cache** comme le catalogue, y compris l'absence de commit (dépôt
  vide) ; un échec ne l'est pas, mais **n'empêche pas la page** : `git log -1` répond alors
  comme git sans accès à l'historique, et tout le reste du dossier s'affiche ;
- seuls l'empreinte, le nom de l'auteur, la date et le message franchissent la couche
  anti-corruption — **jamais l'adresse électronique** de l'auteur ni son compte.

Pour `cd` et `ls`, sans requête :

- `cd` vers un nom qui ne désigne aucun dépôt — inconnu ou ambigu — répond
  `bash: cd: <nom>: No such file or directory`, suivi de la recherche que la ligne aurait été,
  comme une commande introuvable (ADR 0013) ;
- dans un dossier, `ls` écrit les noms visibles ; `ls -a`, `ls -l` et `ls -la` sont des sorties
  de la page, avec ou sans fichiers cachés, en colonnes longues ou non.

## Conséquences

### Positives

- Le dossier répond aux trois réflexes d'un clone : `ls`, `ls -la`, `git log -1`.
- `cd` se comporte comme les autres verbes : une faute de frappe dit son nom.

### Négatives / risques acceptés

- Un visiteur qui ouvre beaucoup de dossiers consomme le quota anonyme. Au pire, le quota
  épuisé fait servir l'instantané au catalogue (ADR 0003) et `git log -1` répond sans
  historique : rien ne casse. Un jeton (`GitHub:Token`) lève la limite.
- `cd huffman`, ambigu, n'entre plus nulle part : il faut `cd Algorithme-de-Huffman`, ou la
  complétion.
