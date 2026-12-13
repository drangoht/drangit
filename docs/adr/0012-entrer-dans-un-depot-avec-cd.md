# ADR-0012 — Entrer dans un dépôt avec `cd`, comme dans un dossier

- **Statut** : Accepté
- **Date** : 2026-12-13
- **Décideurs** : drangoht
- **Amende** : le comportement de `cd <dépôt>` posé par `RepositoryCommand` depuis l'ADR-0008,
  qui ouvrait la fiche du dépôt

## Contexte

L'accueil est devenu une session bash sur une Debian : invite du `.bashrc`, liste écrite comme
un `ls -l`, raccourcis de readline. Une incohérence y saute aux yeux de qui connaît un shell :
`cd drangit` quitte le terminal pour une page web. Dans un terminal, `cd` ne montre rien et
change le dossier courant ; c'est `ls` qui montre ce qu'il contient, `cat` qui ouvre un fichier.

Deux contraintes encadrent la réponse. Le site n'interroge GitHub que pour la liste des dépôts,
sans jeton par défaut (ADR-0003), avec un cache et un instantané de repli (ADR-0004) : chaque
requête de plus entame un quota anonyme de soixante par heure. Et le prompt doit fonctionner
sans JavaScript (ADR-0008) : tout état doit pouvoir voyager dans une requête GET.

## Options envisagées

### A — Garder `cd` comme raccourci vers la fiche

**Avantages** — rien à écrire ; la fiche reste la seule vue d'un dépôt.
**Inconvénients** — la commande la plus naturelle d'un shell y fait autre chose que ce qu'elle
fait partout ailleurs.

### B — Un dossier réel : l'arborescence de la branche par défaut, lue sur GitHub

**Avantages** — `ls` montre les vrais fichiers.
**Inconvénients** — une requête par dépôt visité, sur un quota de soixante par heure partagé
avec la liste ; un cache et un repli de plus à tenir ; `cat` d'un vrai fichier en coûterait une
autre. Amenderait les ADR 0003 et 0004.

### C — Un dossier virtuel, tiré de ce que le site sait déjà

Le dossier d'un dépôt montre ce que le catalogue connaît, présenté comme des fichiers :
`README.md` (nom, descriptions, sujets), `LICENSE` (l'identifiant SPDX), `.git/config`
(l'adresse de clone), un lien `demo -> <adresse>` et un dossier `screenshots/`.

**Avantages** — aucune requête de plus, et le dossier existe aussi quand GitHub ne répond pas ;
chaque fichier dit quelque chose de vrai sur le dépôt.
**Inconvénients** — ce n'est pas le contenu réel du dépôt : `ls` y montre cinq entrées au plus.

### D — La fiche devient le terminal du dépôt

**Inconvénients** — une refonte de la fiche (référencement, captures, liens) en plus du reste,
pour un gain qu'on peut obtenir sans elle.

## Décision

Nous retenons **l'option C**, avec le dossier courant porté par l'adresse de l'accueil.

Parce que :

1. **`cd` doit faire ce qu'il fait partout** : changer de dossier, sans quitter le terminal.
2. **Le quota n'a pas à payer un clin d'œil.** Tout ce que montre le dossier virtuel est déjà
   en mémoire ; rien ne part vers GitHub.
3. **L'état voyage dans l'adresse** (`/fr/?cwd=<dépôt>`) : la page se recharge, se partage et
   fonctionne sans script, le formulaire renvoyant le dossier courant dans un champ caché.

Concrètement :

- `cd <dépôt>` mène à `?cwd=<dépôt>` ; l'invite devient `~/repos/<dépôt>` et l'écran montre
  `ls -la` du dossier, comme l'accueil montre `ls -l` des dépôts.
- Dans un dossier, `ls` sans critère le liste ; `cd ..`, `cd`, `cd ~`, `cd /` remontent ;
  `cd ../<autre>` passe à un autre dépôt ; `open`, `open .` et `xdg-open .` ouvrent la fiche ;
  `cat README.md`, `cat LICENSE`, `cat .git/config` et `tree` répondent sur place.
- `ls` avec un critère, `find` et le reste filtrent comme avant, et ramènent donc à `~/repos`.
- `open <dépôt>` ouvre toujours la fiche : elle reste la vue complète d'un dépôt.

## Conséquences

**Positives** — `cd`, `ls` et `cat` s'enchaînent comme dans un shell ; les fichiers du dossier
sont des liens, donc le dossier se parcourt aussi à la souris et sans JavaScript.

**Négatives** — `cd <dépôt>` ne mène plus à la fiche : qui l'utilisait ainsi doit taper `open`.
Les sorties d'un dossier dépendent du dépôt : le script ne peut plus les trouver toutes dans la
page d'arrivée, et doit reprendre celles de la page qu'il va chercher après chaque `cd`. Le
dossier n'est pas le dépôt réel ; s'il fallait un jour montrer les vrais fichiers, l'option B
resterait ouverte, et ce serait un nouvel ADR.
