# ADR-0017 — Des tubes sur la liste des dépôts

- **Statut** : accepté
- **Date** : 2026-12-13

## Contexte

Un habitué d'un terminal Debian tape `ls | grep kata`, `ls | wc -l` ou `ls | head -n 3` sans
y penser. Le prompt du site lui répond aujourd'hui `ls` en ignorant le reste de la ligne, ou
prend `|` pour un terme de recherche : le réflexe le plus courant après `ls` trahit le décor.

Le prompt a deux moitiés (ADR-0008, ADR-0011) : le parseur serveur, qui connaît le
vocabulaire et traduit une ligne en adresse, et le script, qui ne connaît que les sorties
déjà présentes dans la page. Un tube peut vivre d'un côté ou de l'autre.

## Options

- **A — Un vrai interpréteur de tubes dans le script.** Il filtrerait le texte affiché, comme
  un shell. Mais il ne marcherait pas sans JavaScript, et le script gagnerait des règles
  (ADR-0008 l'interdit) ; pour répondre aussi sans script, il faudrait écrire deux fois chaque
  filtre.
- **B — Le parseur serveur traduit les tubes en critères de la liste.** `grep MOT` devient un
  terme de recherche de plus, `sort` un ordre, `head -n N` une coupe, `wc -l` un compte. Ils
  vivent dans l'adresse comme les autres critères (`?q=`, `&sort=`, `&head=`, `&wc=l`), se
  testent côté serveur, marchent sans JavaScript ; le script n'apprend rien : la ligne part au
  serveur comme toute commande de filtre.
- **C — Des tubes aussi sur les sorties texte** (`help | grep cd`, `history | grep ls`). Ils
  demanderaient l'option A en plus de la B.

## Décision

**Option B**, et seulement sur ce qui produit la liste des dépôts (`ls`, `find`, leurs
drapeaux).

- `grep MOT` (et `grep -i MOT`) ajoute MOT aux termes recherchés : la recherche combine ses
  termes par ET, comme des `grep` enchaînés.
- `sort` trie par nom, `sort -r` dans l'ordre inverse ; sans `sort`, l'ordre reste celui des
  dernières modifications, le dépôt mis en avant en tête.
- `head` coupe à 10 lignes, `head -n N` ou `head -N` à N, et remplace la pagination.
- `wc -l` écrit le nombre de lignes au lieu de la liste.
- Une commande inconnue après `|` est introuvable, comme dans bash (ADR-0013) ; une forme
  connue mais non prise en charge (`grep -v`, `wc -c`…) le dit, avec les formes qui marchent.
- L'ordre des étages est ramené à un ordre canonique : `grep`, puis `sort`, puis `head`, puis
  `wc -l`. L'écho de la page écrit la ligne dans cet ordre, comme il réécrit déjà les drapeaux.

## Conséquences

- `ls | head -n 3 | grep x` donne le même résultat que `ls | grep x | head -n 3`, ce qui n'est
  pas vrai dans bash. Prendre l'ordre au pied de la lettre demanderait une liste d'étages dans
  l'adresse, pour un cas qu'on ne tape presque jamais.
- `help | grep cd` répond toujours `help` en entier : une sortie se résout par son premier mot.
- Dans le dossier d'un dépôt, `ls | …` porte sur la liste des dépôts, comme `ls MOT`.
- Trois paramètres d'adresse de plus ; une liste triée ou coupée a donc son adresse, et elle
  est partageable comme une liste filtrée.
