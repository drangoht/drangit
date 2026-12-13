# ADR-0013 — Répondre « command not found » à ce qui n'est pas une commande

- **Statut** : Accepté
- **Date** : 2026-12-13
- **Décideurs** : drangoht

## Contexte

Depuis l'ADR 0008, le prompt n'a aucune notion d'erreur : ce qui n'est pas une commande connue
est ce qu'on cherche. `huffman` seul vaut `find huffman`, `--demo` seul vaut `ls --demo`. La
règle avait un sens quand le prompt doublait une barre de recherche : il fallait qu'un mot tapé
là donne ce qu'il aurait donné dans la barre.

Deux choses ont changé depuis. La barre a disparu (ADR 0010) : le prompt est la seule
interface, et il enseigne lui-même ses verbes (`help`, les exemples sous la fenêtre, la
complétion). Et l'accueil est devenu une session bash sur une Debian, avec son invite, son
motd, ses `event not found` : un mot inconnu qui lance une recherche est désormais le seul
endroit où le terminal ne se comporte pas comme un terminal. Taper `vim` répond, taper `emacs`
cherche « emacs » dans les dépôts.

## Options envisagées

### A — Garder la recherche implicite

**Avantages** — aucun travail ; un visiteur qui tape un nom de projet tombe dessus.
**Inconvénients** — l'illusion se rompt au premier mot inconnu ; une faute de frappe sur un
verbe (`fnd huffman`) cherche « fnd huffman » et répond « aucun dépôt », sans dire pourquoi.

### B — `bash: foo: command not found`, et rien d'autre

**Avantages** — fidèle ; une faute de frappe est signalée comme telle.
**Inconvénients** — le visiteur qui tapait un nom de projet perd ce qui marchait, sans
indication de ce qu'il aurait fallu taper.

### C — `command not found`, suivi d'une suggestion quand la ligne aurait trouvé des dépôts

Comme le paquet `command-not-found` de Debian, qui propose le paquet à installer : si la ligne,
prise comme une recherche, désigne des dépôts, une ligne de commentaire le dit et donne la
commande à taper, en lien.

**Avantages** — fidèle, et rien n'est perdu : la recherche est à un clic ou à une commande,
nommée, ce qui enseigne `find` au passage.
**Inconvénients** — la suggestion coûte un filtrage du catalogue côté serveur ; une ligne de
plus à traduire.

## Décision

Nous retenons **l'option C**.

- Le premier mot d'une ligne qui n'est ni un verbe du parseur, ni une sortie de la page, rend
  `bash: <mot>: command not found` — traduit comme bash le traduit (`commande introuvable` en
  français). Un drapeau seul (`--demo`) est un mot comme un autre.
- La réponse est une sortie, pas une adresse : la page est rendue sur place, comme `help`,
  sans redirection, et le script l'empile sans écrire l'adresse dans l'historique.
- Si la ligne, prise comme une recherche, trouve des dépôts, une ligne `# N dépôts
  correspondent : find <ligne>` suit, en lien vers la liste filtrée.
- `clear` rejoint les verbes du parseur (retour à l'accueil) : le script le traitait déjà sur
  place, il ne doit pas devenir introuvable sans JavaScript.
- `cd` et `open` vers un nom qui ne désigne aucun dépôt gardent leur repli sur la recherche :
  c'est la recherche qui montre les candidats d'un nom ambigu, et cette décision ne porte que
  sur les commandes inconnues.

## Conséquences

**Positives** — le terminal ne trahit plus son illusion au premier mot inconnu ; une faute de
frappe sur un verbe est signalée ; la recherche reste accessible et devient explicite.

**Négatives** — **changement de comportement** : un mot seul ne cherche plus. Une adresse
`?c=huffman` partagée mène désormais à la réponse `command not found` et à sa suggestion, plus
à la liste filtrée. Les adresses de filtre (`?q=`, `?topic=`…) ne changent pas. Le serveur rend
une page de plus par mot inconnu, comme pour toute commande.

**Neutres / à surveiller** — `cd` vers un nom inconnu pourrait répondre `No such file or
directory` ; non retenu tant que la recherche y est la réponse utile.

## Suivi

- [x] `RepositoryCommand.NotFound`, testé dans le parseur.
- [x] Test d'intégration : la page répond sans redirection, avec le message et la suggestion.
- [x] Le script ne pousse dans l'historique que les adresses où le serveur a redirigé.
