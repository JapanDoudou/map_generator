# ADR 0014 — Directions aval sur huit voisins

**Statut** — Accepté le 2026-12-20 pour [MG-037](../../tickets/F08.md).

## Contexte et options

La [surface de drainage](0013-drainage.md) comporte des plateaux. Une préférence locale sur les égalités peut produire des cycles. Modifier les altitudes par un epsilon perturberait les pentes et la mesure des chutes.

## Décision

Sur la surface en mètres, choisir la plus forte pente descendante sur huit voisins. Comparer les pentes positives au carré en entiers 64 bits, avec un pas diagonal de longueur au carré double. À égalité, retenir le plus petit indice par ligne. Depuis les eaux et les tuiles ayant une pente descendante, parcourir les plateaux en largeur, en ordre de lecture pour les départs et les voisins. Chaque pas aval diminue l’altitude ou le nombre de pas restants vers une sortie de plateau.

Dans Core, une couche contient l’indice aval par ligne ou −1 pour toute eau terminale. Le pipeline naturel partagé fournit relief, drainage et directions. Le contrat indépendant d’Atlas accepte une couche facultative, avec −1 pour l’océan et −2 pour un lac. L’adaptateur traduit les exutoires. Les générateurs sans hydrologie conservent leur affichage.

## Conséquences et vérification

Le parcours est séquentiel, déterministe et linéaire en temps et mémoire. Vérifier les trajets depuis chaque tuile, les diagonales, les égalités et les exutoires. Comparer les découpages et contrôler le survol dans Atlas. Les aperçus physiques PPM et PGM conservent leur format.
