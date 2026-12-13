# ADR-0015 — Afficher toutes les pages dans la fenêtre de terminal

- **Statut** : Accepté
- **Date** : 2026-12-13
- **Décideurs** : drangoht
- **Remplace en partie** : ADR-0009 (la vignette dessinée de la fiche)

## Contexte

L'accueil est une session bash sur une Debian (ADR 0010 à 0013) : barre de titre, motd, invite,
sorties empilées. Les autres pages n'ont pas suivi. La fiche d'un dépôt, « À propos », la page
introuvable et la page d'erreur sont restées des pages web : un fil d'Ariane, un grand titre,
des boutons, une vignette dessinée en dégradé. Taper `open huffman` fait donc quitter le
terminal pour une page qui n'en a ni l'aspect ni le prompt — il faut revenir à l'accueil pour
taper la commande suivante.

## Options envisagées

### A — Laisser ces pages telles quelles

**Avantages** — aucun travail ; la fiche garde sa mise en page riche.
**Inconvénients** — le site change de nature à chaque clic ; ces pages n'ont pas de prompt.

### B — Les encadrer dans la fenêtre sans changer leur contenu

**Avantages** — peu de travail : la barre de titre et le prompt suffisent.
**Inconvénients** — une fenêtre de terminal qui contient des boutons et une vignette n'est
pas un terminal ; l'illusion tient moins qu'avec des pages franchement web.

### C — Donner à chaque page la sortie de la commande qui l'aurait produite

- la fiche d'un dépôt est **sa page de manuel** : `man <dépôt>`, section 7, avec NOM,
  SYNOPSIS (`git clone`), DESCRIPTION, SUJETS, INFORMATIONS, CAPTURES, VOIR AUSSI ;
- « À propos » est **`finger drangoht`** : l'en-tête de finger reste en anglais, comme le motd
  (c'est ainsi que Debian l'écrit), le « Plan » est traduit ;
- une adresse inconnue est un **`cd` dans un dossier qui n'existe pas** ; un dépôt inconnu,
  un `man` sans page, avec la réponse de man-db déjà rendue sur l'accueil ;
- une erreur serveur est une **erreur de segmentation**, suivie de l'identifiant de requête.

Chaque page se termine par le prompt, qui envoie la commande à l'accueil.

**Avantages** — on ne sort plus du terminal ; chaque page a un prompt ; les sections de man
portent exactement ce que la fiche disait.
**Inconvénients** — la fiche perd sa vignette et ses boutons ; les liens deviennent du texte
souligné, moins visibles qu'un bouton.

## Décision

Nous retenons **l'option C**.

Parce que :

1. **Le prompt suit le visiteur.** Après `open huffman`, la commande suivante se tape là où
   l'on est, sans revenir en arrière.
2. **man a déjà la forme d'une fiche.** Ses sections sont des rubriques nommées, et VOIR AUSSI
   est l'endroit naturel des liens sortants.
3. **La vignette n'a plus de place.** Elle comblait un trou dans une grille qui n'existe plus
   (ADR 0010) ; un terminal n'affiche pas de dégradé derrière un titre. Les vraies captures,
   elles, montrent le projet et restent, dans leur section.

## Conséquences

### Positives

- La fenêtre, l'invite et le prompt sont des composants partagés (`TerminalWindow`,
  `PromptText`, `PromptForm`), et le formulaire part toujours vers l'accueil.
- Le code de la vignette (`RepositoryCover`, le dégradé et l'inclinaison de `RepositoryVisual`)
  disparaît. `InkOf`, qui colore le langage dans `ls -l`, reste.

### Négatives / risques acceptés

- Les liens d'une page de manuel sont moins saillants que des boutons : « voir sur GitHub »
  devient une adresse dans VOIR AUSSI.
- La largeur de 78 colonnes de l'en-tête de man ne tient pas sur un téléphone : l'en-tête se
  replie comme le reste du texte.

### Ce qui reste valable de l'ADR-0009

La carte de GitHub n'est toujours affichée nulle part, et `og:image` prend toujours la capture
du fichier éditorial ou l'image du site.
