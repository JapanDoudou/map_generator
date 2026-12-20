# ADR 0018 — Sinuosité du drainage

**Statut** — Accepté le 2026-12-20 pour [MG-090](../../tickets/F08.md).

## Contexte et options

Le D8 favorise les grands alignements sur les versants réguliers. Déplacer les pixels après creusement désynchroniserait les lits et les débits.

## Décision

Pondérer les pentes descendantes de [D8](0014-directions-aval.md) avec un champ vectoriel de Perlin en coordonnées mondiales avant le cumul des apports. Sur les plateaux, propager les sorties par coût croissant avec un coût positif par tuile modulé par le bruit. Départager les égalités par indice. La file de priorité ajoute un coût O(P log P) pour P cellules de plateau. Ajouter au profil v1 et à Atlas une intensité de 0 à 100, par défaut 70. Zéro restitue le D8 historique.

## Conséquences et vérification

Les sources et les bassins peuvent changer. Contrôler les alignements, le bilan, les exutoires et la reproductibilité par découpage.
